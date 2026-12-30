using System;
using System.Collections.Generic;
using HtmlUi.Css;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Cascade;

/// <summary>Custom property inheritance: computed values, keyword handling and cycle safety.</summary>
internal sealed class VariableScopeTests
{
    [Test] public void EmptyOwnReturnsInheritedItself()
    {
        var inherited = new Dictionary<string, string> { ["--a"] = "1px" };
        Assert.AreSame(inherited, VariableScope.Create(new Dictionary<string, string>(), inherited));
        Assert.AreSame(VariableScope.Empty, VariableScope.Create(null, VariableScope.Empty));
    }

    [Test] public void OwnOverlaysInheritedWithoutMutatingTheParent()
    {
        var inherited = new Dictionary<string, string> { ["--a"] = "1px", ["--b"] = "2px" };
        var result = VariableScope.Create(new Dictionary<string, string> { ["--b"] = "9px", ["--c"] = "3px" }, inherited);
        Assert.AreEqual("1px", result["--a"]);
        Assert.AreEqual("9px", result["--b"]);
        Assert.AreEqual("3px", result["--c"]);
        Assert.AreEqual("2px", inherited["--b"]);
    }

    [Test] public void OwnValueResolvesThroughInherited()
    {
        var inherited = new Dictionary<string, string> { ["--base"] = "7px" };
        var result = VariableScope.Create(new Dictionary<string, string> { ["--derived"] = "var(--base)" }, inherited);
        Assert.AreEqual("7px", result["--derived"]);
    }

    [Test] public void OwnValueResolvesThroughOwnSibling()
    {
        var result = VariableScope.Create(
            new Dictionary<string, string> { ["--a"] = "var(--b)", ["--b"] = "4px" },
            VariableScope.Empty);
        Assert.AreEqual("4px", result["--a"]);
    }

    [Test] public void SelfReferenceIsInvalidEvenWithAnInheritedValue()
    {
        var inherited = new Dictionary<string, string> { ["--a"] = "5px" };
        var result = VariableScope.Create(new Dictionary<string, string> { ["--a"] = "var(--a)" }, inherited);
        Assert.IsFalse(result.ContainsKey("--a"));
    }

    [Test] public void CycleRemovesTheName()
    {
        var result = VariableScope.Create(
            new Dictionary<string, string> { ["--a"] = "var(--b)", ["--b"] = "var(--a)" },
            VariableScope.Empty);
        Assert.IsFalse(result.ContainsKey("--a"), "a cyclic reference must be guaranteed-invalid");
        Assert.IsFalse(result.ContainsKey("--b"), "a cyclic reference must be guaranteed-invalid");
    }

    [Test] public void UnresolvableReferenceRemovesTheName()
    {
        var result = VariableScope.Create(
            new Dictionary<string, string> { ["--a"] = "var(--missing)" },
            VariableScope.Empty);
        Assert.IsFalse(result.ContainsKey("--a"));
    }

    [Test] public void FallbackIsUsedForAMissingReference()
    {
        var result = VariableScope.Create(
            new Dictionary<string, string> { ["--a"] = "var(--missing, 3px)" },
            VariableScope.Empty);
        Assert.AreEqual("3px", result["--a"]);
    }

    [Test] public void InitialRemovesTheName()
    {
        var inherited = new Dictionary<string, string> { ["--a"] = "5px" };
        var result = VariableScope.Create(new Dictionary<string, string> { ["--a"] = "initial" }, inherited);
        Assert.IsFalse(result.ContainsKey("--a"));
    }

    /// <summary>inherit and unset both take the parent's value.</summary>
    [TestCase("inherit")]
    [TestCase("unset")]
    public void InheritAndUnsetTakeTheParentValue(string keyword)
    {
        var inherited = new Dictionary<string, string> { ["--a"] = "5px" };
        var result = VariableScope.Create(new Dictionary<string, string> { ["--a"] = keyword }, inherited);
        Assert.AreEqual("5px", result["--a"]);
    }

    [Test] public void InheritWithoutParentValueRemovesTheName()
    {
        var result = VariableScope.Create(new Dictionary<string, string> { ["--a"] = "inherit" }, VariableScope.Empty);
        Assert.IsFalse(result.ContainsKey("--a"));
    }

    [Test] public void KeywordsAreMatchedCaseInsensitivelyAndTrimmed()
    {
        var result = VariableScope.Create(new Dictionary<string, string> { ["--a"] = "  INITIAL " }, VariableScope.Empty);
        Assert.IsFalse(result.ContainsKey("--a"));
    }

    [Test] public void HugeCyclicChainTerminates()
    {
        var own = new Dictionary<string, string>();
        for (int i = 0; i < 500; i++) own[$"--n{i}"] = $"var(--n{i + 1})";
        own["--n500"] = "var(--n0)";
        var result = VariableScope.Create(own, VariableScope.Empty);
        Assert.IsFalse(result.ContainsKey("--n0"));
        Assert.AreEqual(0, result.Count);
    }

    [Test] public void SeededFuzzNeverThrowsAndAlwaysReturnsUsableScope()
    {
        var random = new SeededRandom(12345);
        string[] fragments = ["var(--a)", "var(--b)", "var(--a, 1px)", "var(", ")", "--a", "calc(", "1px", "initial", "", "var(--missing)"];
        for (int trial = 0; trial < 2000; trial++)
        {
            var own = new Dictionary<string, string>();
            int count = random.Next(0, 5);
            for (int i = 0; i < count; i++)
                own[$"--v{i}"] = string.Join(" ", fragments[random.Next(fragments.Length)], fragments[random.Next(fragments.Length)]);
            var result = VariableScope.Create(own, VariableScope.Empty);
            Assert.IsNotNull(result);
            foreach (var pair in result) Assert.IsNotNull(pair.Value);
        }
    }

    [Test] public void ThousandsOfCustomPropertiesComplete()
    {
        var own = new Dictionary<string, string>(5000);
        for (int i = 0; i < 5000; i++) own[$"--p{i}"] = i + "px";
        var result = VariableScope.Create(own, VariableScope.Empty);
        Assert.AreEqual(5000, result.Count);
        Assert.AreEqual("4999px", result["--p4999"]);
    }

    [Test] public void AReferenceToItselfIsInvalidEvenWhenTheParentHasAValue()
        => Assert.IsFalse(VariableScope.Create(new Dictionary<string, string> { ["--a"] = "calc(var(--a) + 1px)" }, new Dictionary<string, string> { ["--a"] = "1px" }).ContainsKey("--a"));

    private static IReadOnlyDictionary<string, string> Scope(IReadOnlyDictionary<string, string> inherited, params (string Name, string Value)[] own)
    {
        var declared = new Dictionary<string, string>();
        foreach (var (name, value) in own) declared[name] = value;
        return VariableScope.Create(declared, inherited);
    }

    /// <summary>A sibling variable sees what the keyword resolves to, not the keyword.</summary>
    [TestCase("initial", "9px")]
    [TestCase("inherit", "5px")]
    [TestCase("unset", "5px")]
    public void ASiblingSeesWhatAKeywordMeansAndNotTheKeyword(string keyword, string expected)
    {
        var inherited = new Dictionary<string, string> { ["--a"] = "5px" };
        Assert.AreEqual(expected, Scope(inherited, ("--b", "var(--a, 9px)"), ("--a", keyword))["--b"]);
        Assert.AreEqual(expected, Scope(inherited, ("--a", keyword), ("--b", "var(--a, 9px)"))["--b"]);
    }

    [Test] public void AFallbackReplacesAnInvalidVariable()
        => Assert.AreEqual("4px", Scope(VariableScope.Empty, ("--b", "var(--a, 4px)"), ("--a", "var(--missing)"))["--b"]);

    [Test] public void AFallbackReplacesAVariableThatIsPartOfACircle()
    {
        var scope = Scope(VariableScope.Empty, ("--c", "var(--a, 4px)"), ("--a", "var(--b)"), ("--b", "var(--a)"));
        Assert.AreEqual("4px", scope["--c"]);
        Assert.AreEqual(1, scope.Count);
    }

    [Test] public void AFallbackDoesNotSaveAMemberOfACircle()
        => Assert.AreEqual(0, Scope(VariableScope.Empty, ("--a", "var(--b, 1px)"), ("--b", "var(--a, 2px)")).Count);

    [Test] public void AMemberOfACircleSpoilsNothingBesideIt()
        => Assert.AreEqual("1px 3px", Scope(VariableScope.Empty, ("--x", "var(--a, 1px) var(--y)"), ("--a", "var(--a)"), ("--y", "3px"))["--x"]);

    [Test] public void LongChainsResolve()
    {
        var own = new Dictionary<string, string>();
        for (int i = 0; i < 100; i++) own[$"--v{i}"] = $"var(--v{i + 1})";
        own["--v100"] = "1px";
        Assert.AreEqual("1px", VariableScope.Create(own, VariableScope.Empty)["--v0"]);
    }
}
