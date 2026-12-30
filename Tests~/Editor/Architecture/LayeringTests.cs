using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace HtmlUi.Tests.Architecture;

/// <summary>Keeps the source tree true to the layer table in Documentation~/architecture.md section 2.</summary>
internal sealed class LayeringTests
{
    private const int MaxLines = 500;

    /// <summary>Allowed references per layer, mirroring architecture §2.</summary>
    private static readonly Dictionary<string, string[]> Allowed = new()
    {
        ["Dom"] = [], ["Text"] = [], ["Css"] = ["Dom"], ["Layout"] = ["Dom", "Css", "Text"],
        ["Paint"] = ["Dom", "Css", "Text", "Layout"], ["Engine"] = ["Dom", "Css", "Text", "Layout", "Paint"],
        ["Raster"] = ["Css", "Paint", "Text"],
    };

    /// <summary>Path of the Runtime folder, from this file's location.</summary>
    private static string Runtime([CallerFilePath] string path = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path), "../../../Runtime"));

    /// <summary>Lists every rule break as "file: problem" so one run shows all of them.</summary>
    private static void Check(System.Func<string, string, string> problem)
    {
        var found = from layer in Allowed.Keys
                    from file in Directory.GetFiles(Path.Combine(Runtime(), layer), "*.cs", SearchOption.AllDirectories)
                    let text = problem(layer, File.ReadAllText(file))
                    where text != null
                    select $"{Path.GetRelativePath(Runtime(), file)}: {text}";
        Assert.That(string.Join("\n", found), Is.Empty);
    }

    /// <summary>Each asmdef references exactly the layers below it and stays engine-free.</summary>
    [Test]
    public void LayersReferenceOnlyTheLayersBelowThem() => Assert.Multiple(() =>
    {
        foreach (var (layer, below) in Allowed)
        {
            string asmdef = File.ReadAllText(Path.Combine(Runtime(), layer, $"HtmlUi.{layer}.asmdef"));
            var references = Regex.Matches(Regex.Match(asmdef, "\"references\"\\s*:\\s*\\[([^\\]]*)\\]").Groups[1].Value, "\"HtmlUi\\.(\\w+)\"");
            Assert.That(references.Select(m => m.Groups[1].Value), Is.EquivalentTo(below), layer);
            Assert.That(asmdef, Does.Match("\"noEngineReferences\"\\s*:\\s*true"), layer);
        }
    });

    /// <summary>No core file may name UnityEngine/UnityEditor (the core stays engine-free).</summary>
    [Test]
    public void CoreNeverNamesUnity() => Check((_, s) => Regex.IsMatch(s, @"\bUnity(Engine|Editor)\b") ? "names Unity" : null);

    /// <summary>Every file declares its layer's file-scoped namespace (assembly files excepted).</summary>
    [Test]
    public void FilesDeclareTheirLayerNamespace() => Check((layer, s) =>
        s.Contains("[assembly:", StringComparison.Ordinal) || Regex.IsMatch(s, $@"^namespace HtmlUi\.{layer};", RegexOptions.Multiline) ? null : "wrong or block namespace");

    /// <summary>One top-level type per file.</summary>
    [Test]
    public void FilesHoldOneType() => Check((_, s) =>
        Regex.Count(s, @"^(?:public|internal)[\w ]*\b(?:class|struct|enum|interface|record)\b", RegexOptions.Multiline) > 1 ? "more than one type" : null);

    /// <summary>Files stay under the 500-line cap.</summary>
    [Test]
    public void FilesStaySmall() => Check((_, s) => s.Count(c => c == '\n') > MaxLines ? "too long" : null);

    /// <summary>#nullable enable everywhere, never disabled or restored mid-file.</summary>
    [Test]
    public void NullCheckingIsOnEverywhere()
    {
        var files = from file in Directory.GetFiles(Runtime(), "*.cs", SearchOption.AllDirectories)
                         let text = File.ReadAllText(file)
                         where !text.Contains("[assembly:", StringComparison.Ordinal) && (!text.StartsWith("#nullable enable", StringComparison.Ordinal) || Regex.IsMatch(text, "#nullable (disable|restore)"))
                         select Path.GetRelativePath(Runtime(), file);
        Assert.That(string.Join("\n", files), Is.Empty, "must start with #nullable enable");
    }

    /// <summary>Knowledge that lives in one file: when it changes, only that file does.</summary>
    [TestCase(@"TagName\s*(==|!=|is|is not)\s*\(?""(input|button)""", "FormControls.cs", TestName = "Only_FormControls_knows_what_a_control_is")]
    [TestCase(@"Stack<(Node|Element|T)>", "TreeWalk.cs", TestName = "Only_TreeWalk_walks_the_document")]
    [TestCase(@"AfterComment\(string|AfterString\(string|""\*/""", "StyleTextReader.cs", TestName = "Only_StyleTextReader_knows_strings_and_comments")]
    [TestCase(@"=>\s*new (Linear|Radial|Conic)Sampler\b", "GradientSampler.cs", TestName = "Only_GradientSampler_knows_the_kinds")]
    public void KnowledgeHasOneHome(string pattern, string home)
    {
        var strangers = from file in Directory.GetFiles(Runtime(), "*.cs", SearchOption.AllDirectories)
                        where Path.GetFileName(file) != home && Regex.IsMatch(File.ReadAllText(file), pattern)
                        select Path.GetRelativePath(Runtime(), file);
        Assert.That(string.Join("\n", strangers), Is.Empty, $"use {home} instead");
        string text = File.ReadAllText(Directory.GetFiles(Runtime(), home, SearchOption.AllDirectories).Single());
        Assert.That(text, Does.Match(pattern), $"the rule no longer finds what it guards in {home}");
    }

    /// <summary>No mutable static fields (const/readonly only), so nothing leaks between pages.</summary>
    [Test]
    public void NoMutableStatics() => Check((_, s) =>
        Regex.Match(s, @"^\s*(?:(?:public|private|internal)\s+)?static\s+(?!readonly\b|bool operator)[\w<>\[\],.? ]+\s_?\w+\s*(?:=[^>].*)?;", RegexOptions.Multiline) is { Success: true } m ? m.Value.Trim() : null);
}
