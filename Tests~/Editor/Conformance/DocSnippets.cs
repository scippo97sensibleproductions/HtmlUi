using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;
using HtmlUi.Paint;
using HtmlUi.Raster;
using HtmlUi.Text;
using NUnit.Framework;
using UnityEngine;

namespace HtmlUi.Tests.Conformance;

/// <summary>
/// Compiles every fenced csharp block in guide.md / README.md against the real Runtime assemblies,
/// so a renamed API breaks a test instead of rotting in the docs. Blocks are compiled in two
/// shapes: statement fragments inside a harness method (with the variables the guide assumes),
/// and member-shaped blocks (usings + fields/methods) as a class body. The HtmlUi assemblies are
/// referenced by file (the Tools~ Unity project does not build in CI: Unity's InputSystem was
/// compiled against the real core library, which conflicts with the reference pack), and the
/// UnityEngine/InputSystem surface the docs call is stubbed in HtmlUi.DocStubs at those exact
/// signatures. architecture.md signature sketches are prose and are checked by name.
/// </summary>
internal sealed class DocSnippets
{
    private static string ReadDoc(string relative) =>
        File.ReadAllText(Path.Combine(BrowserPage.Folder, "../../../../" + relative));

    private static IEnumerable<(string Source, int Index, string Code)> Blocks(string relative)
    {
        string text = ReadDoc(relative).ReplaceLineEndings("\n");
        int index = 0;
        foreach (Match block in Regex.Matches(text, "```csharp\n(.*?)```", RegexOptions.Singleline))
            yield return (relative, ++index, block.Groups[1].Value);
    }

    private static IEnumerable<TestCaseData> GuideAndReadmeBlocks()
    {
        foreach (var (source, index, code) in Blocks("Documentation~/guide.md").Concat(Blocks("README.md")))
            yield return new TestCaseData(source, index, code).SetName($"{source} csharp #{index}");
    }

    private const string Prelude = """
        using System;
        using System.Collections.Generic;
        using System.Globalization;
        using System.Linq;
        using HtmlUi.Css;
        using HtmlUi.Dom;
        using HtmlUi.Engine;
        using HtmlUi.Layout;
        using HtmlUi.Paint;
        using HtmlUi.Raster;
        using HtmlUi.Text;
        using HtmlUi.Unity;
        using UnityEngine;
        using UnityEngine.InputSystem;

        namespace DocHarness;

        public sealed class Player { public int Id { get; set; } public string Name { get; set; } = ""; public bool IsReady { get; set; } }
        public sealed class Item { public int Id { get; set; } }

        public sealed class Harness
        {
            private UiPage page = null!;
            private HtmlUiView view = null!;
            private Element slider = null!;
            private Element select = null!;
            private Element radio = null!;
            private Element e = null!;
            private Element parent = null!;
            private List<Player> players = null!;
            private List<Item> items = null!;
            private int myId;
            private int key;
            private float speed;
            private float health;
            private string shopHtml = "";
            private byte[] fontBytes = Array.Empty<byte>();
            private Texture texture = null!;
            private RenderTexture renderTexture = null!;
            private TranslationTable table = null!;
            private IHtmlUiInputSource mySource = null!;
            private IHtmlUiKeyboard myKeyboard = null!;
            private void SetVolume(float value) { }
            private void Save() { }
            private void SetShake(bool value) { }
            private void SetName(string? value) { }
            private void SetLanguage(string? value) { }
            private void FillRow(Element row, Player player) { }
            private void Kick(Player player) { }
            private void OnLoaded(HtmlUiView v) { }
        """;

    private static string WrapStatements(string code) =>
        Prelude + "\n    private void Block()\n    {\n" + code + "\n    }\n}\n";

    private static string WrapMembers(string code)
    {
        // Blocks with their own usings and member declarations: usings go above the namespace,
        // the rest is compiled as the class body.
        var lines = code.ReplaceLineEndings("\n").Split('\n');
        var usings = lines.Where(static l => l.StartsWith("using ", StringComparison.Ordinal)).ToList();
        var rest = string.Join("\n", lines.Where(static l => !l.StartsWith("using ", StringComparison.Ordinal)));
        return Prelude + "\n" + string.Join("\n", usings) + "\n" + rest + "\n}\n";
    }

    private static bool LooksLikeMembers(string code) =>
        Regex.IsMatch(code, "(?m)^using\\s") || Regex.IsMatch(code, "(?m)^\\s*(public|private|protected|internal)\\s+(static\\s+)?(void|Task|[\\w<>,\\[\\]?]+)\\s+\\w+\\s*(\\(|\\{)");

    private static Microsoft.CodeAnalysis.CSharp.CSharpCompilation CreateCompilation(string source)
    {
        var tree = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(source,
            new Microsoft.CodeAnalysis.CSharp.CSharpParseOptions(Microsoft.CodeAnalysis.CSharp.LanguageVersion.Preview));
        var refs = new List<Microsoft.CodeAnalysis.MetadataReference>();
        foreach (var asm in new[]
                 {
                     typeof(object).Assembly, typeof(UiPage).Assembly, typeof(Element).Assembly,
                     typeof(LayoutBox).Assembly, typeof(DisplayList).Assembly,
                     typeof(RasterImage).Assembly, typeof(FontFace).Assembly,
                 })
            refs.Add(Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(asm.Location));
        // HtmlUi.Unity and the Css assembly are not referenced by this test project (the Tools~
        // Unity build cannot resolve Unity's InputSystem surface), so reference their built
        // assemblies by path; the Unity-shaped stub surface comes from HtmlUi.DocStubs.
        string bin = Path.Combine(BrowserPage.Folder, "../../../../Tools~/build");
        var paths = new[]
        {
            Path.Combine(bin, "Unity/bin/Release/net10.0/HtmlUi.Unity.dll"),
            Path.Combine(bin, "Css/bin/Release/net10.0/HtmlUi.Css.dll"),
            Path.Combine(BrowserPage.Folder, "UnityStubs/bin/Release/net10.0/HtmlUi.DocStubs.dll"),
        };
        foreach (string path in paths)
        {
            if (File.Exists(path)) refs.Add(Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(path));
            else Assert.Ignore($"Doc compile-check reference missing (build Tools~ first): {path}");
        }
        return Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create("DocBlocks-" + Guid.NewGuid().ToString("N"),
            new[] { tree }, refs,
            new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions(Microsoft.CodeAnalysis.OutputKind.DynamicallyLinkedLibrary));
    }

    /// <summary>Every fenced csharp block in the guide/README compiles against the real API.</summary>
    [TestCaseSource(nameof(GuideAndReadmeBlocks))]
    public void GuideAndReadmeBlocksCompile(string source, int index, string code)
    {
        string full = LooksLikeMembers(code) ? WrapMembers(code) : WrapStatements(code);
        var compilation = CreateCompilation(full);
        var errors = compilation.GetDiagnostics()
            .Where(static d => d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error)
            .Select(static d => d.ToString())
            .ToList();
        Assert.IsEmpty(errors, $"{source} csharp block #{index} does not compile:\n{string.Join("\n", errors)}\n--- block ---\n{code}");
    }

    /// <summary>architecture.md signature sketches name real types/members after the 0.1.7 renames (they are prose, not code).</summary>
    [Test] public void ArchitectureSignaturesNameRealTypes()
    {
        string arch = ReadDoc("Documentation~/architecture.md");
        string[] banned = { "DirtyFlags", "FontStack", "StyleAttribute", ".Stop(", "PaintVertex[] Vertices", "int[] Indices", "string Url", "Action<Element?> FocusChanged", "Action<Element> Activated" };
        foreach (string name in banned)
            Assert.IsFalse(arch.Contains(name, StringComparison.Ordinal), $"architecture.md still names the removed/renamed '{name}'.");
        string[] required = { "DirtyKind", "FontChain", "StyleText", "IReadOnlyList<PaintVertex> Vertices", "IReadOnlyList<int> Indices", "EventHandler<FocusChangedEventArgs>", "EventHandler<ActivatedEventArgs>" };
        foreach (string name in required)
            Assert.IsTrue(arch.Contains(name, StringComparison.Ordinal), $"architecture.md should name '{name}' after the 0.1.7 renames.");
    }
}
