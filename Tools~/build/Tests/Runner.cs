#nullable enable
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework.Api;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;

/// <summary>Runs the package tests with NUnit's own engine: [--layer Name] [--filter text].</summary>
internal static class Runner
{
    /// <summary>Runs the suite; exit 101 when nothing ran, else the failure count (capped at 100).</summary>
    private static int Main(string[] args)
    {
        string? layer = Option(args, "--layer"), text = Option(args, "--filter");
        var runner = new NUnitTestAssemblyRunner(new DefaultTestAssemblyBuilder());
        runner.Load(Assembly.GetExecutingAssembly(), new Dictionary<string, object>());
        ITestResult result = runner.Run(TestListener.NULL, new NameFilter(layer, text));
        PrintFailures(result);
        int ran = result.PassCount + result.FailCount;
        Console.WriteLine($"{result.PassCount} passed, {result.FailCount} failed, {result.SkipCount + result.InconclusiveCount} skipped");
        return ran == 0 ? 101 : Math.Min(result.FailCount, 100);
    }

    /// <summary>Value after a --name flag, or null.</summary>
    private static string? Option(string[] args, string name) =>
        Array.IndexOf(args, name) is >= 0 and var i && i + 1 < args.Length ? args[i + 1] : null;

    /// <summary>Prints failures depth-first, own failures of a suite included.</summary>
    private static void PrintFailures(ITestResult result)
    {
        bool own = !result.HasChildren || result.FailCount == 0 || result.ResultState.Site is FailureSite.SetUp or FailureSite.TearDown;
        if (own && result.ResultState.Status == TestStatus.Failed) PrintFailure(result);
        foreach (ITestResult child in result.Children) PrintFailures(child);
    }

    /// <summary>Prints one failure; on GitHub also as an annotation, which is readable without the log.</summary>
    private static void PrintFailure(ITestResult result)
    {
        string text = $"{result.FullName}: {result.Message}";
        Console.WriteLine("FAIL " + text);
        if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true")
            Console.WriteLine("::error title=Test failed::" + text.Replace("%", "%25", StringComparison.Ordinal).Replace("\r", "%0D", StringComparison.Ordinal).Replace("\n", "%0A", StringComparison.Ordinal));
    }

    /// <summary>Selects test cases by layer namespace and by a part of the full name.</summary>
    private sealed class NameFilter(string? layer, string? text) : TestFilter
    {
        public override bool Match(ITest test) => !test.IsSuite
            && (layer is null || test.FullName.StartsWith($"HtmlUi.Tests.{layer}.", StringComparison.OrdinalIgnoreCase))
            && (text is null || test.FullName.Contains(text, StringComparison.OrdinalIgnoreCase));

        /// <summary>Serializes as a plain name element for the runner XML.</summary>
        public override TNode AddToXml(TNode parentNode, bool recursive) => parentNode.AddElement("name");
    }
}