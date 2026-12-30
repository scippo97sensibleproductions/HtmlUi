using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using NUnit.Framework;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;

namespace HtmlUi.Tests.Engine;

/// <summary>Reading pages and their stylesheets through an in-memory loader.</summary>
[TestFixture]
internal sealed class PageLoaderTests
{
    /// <summary>Load.</summary>
    private static LoadedDocument Load(MemoryLoader loader, string path) => new PageLoader(loader).Load(path);

    /// <summary>Find.</summary>
    private static Diagnostic Find(DiagnosticBag bag, string code) => bag.Items.FirstOrDefault(d => d.Code == code);

    /// <summary>Matches tag.</summary>
    private static bool MatchesTag(Stylesheet sheet, int rule, string tag)
    {
        Element probe = new Document().CreateElement(tag);
        return sheet.Rules[rule].Selectors.Matches(probe);
    }

    private static string DeclarationValue(Stylesheet sheet, int rule, int declaration) => sheet.Rules[rule].Declarations[declaration].Value;

    private sealed class RefusingLoader : MemoryLoader
    {
        public override string Resolve(string basePath, string relative) => null;
    }

    [Test] public void AStylesheetOutsideTheFolderIsReported()
    {
        var loader = new RefusingLoader().Add("t.html", "<!doctype html><html><head><title>t</title><link rel=stylesheet href='../other/a.css'></head><body>x</body></html>");
        var loaded = new PageLoader(loader).Load("t.html");
        bool reported = false;
        foreach (var item in loaded.Document.Diagnostics.Items) reported |= item.Code == "LOAD001" && item.Message.Contains("../other/a.css", StringComparison.Ordinal);
        Assert.IsTrue(reported);
    }

    /// <summary>Order link and style follow document order.</summary>
    [Test]
    public void OrderLinkAndStyleFollowDocumentOrder()
    {
        var loader = new MemoryLoader()
            .Add("index.html", """
                <html><head>
                <link rel="stylesheet" href="a.css">
                <style>p{color:red}</style>
                <link rel="alternate stylesheet" href="b.css">
                </head><body><p>x</p></body></html>
                """)
            .Add("a.css", "a{color:#111}")
            .Add("b.css", "b{color:#222}");
        LoadedDocument loaded = Load(loader, "index.html");
        Assert.That(loaded.Stylesheets.Count, Is.EqualTo(3));
        Assert.That(MatchesTag(loaded.Stylesheets[0], 0, "a"), Is.True);
        Assert.That(MatchesTag(loaded.Stylesheets[0], 0, "p"), Is.False);
        Assert.That(MatchesTag(loaded.Stylesheets[1], 0, "p"), Is.True);
        Assert.That(MatchesTag(loaded.Stylesheets[2], 0, "b"), Is.True);
        Assert.That(MatchesTag(loaded.Stylesheets[2], 0, "a"), Is.False);
    }

    /// <summary>Non stylesheet link is ignored.</summary>
    [Test]
    public void NonStylesheetLinkIsIgnored()
    {
        var loader = new MemoryLoader()
            .Add("index.html", """
                <html><head><link rel="icon" href="favicon.ico"></head><body></body></html>
                """)
            .Add("favicon.ico", "not css");
        LoadedDocument loaded = Load(loader, "index.html");
        Assert.That(loaded.Stylesheets, Is.Empty);
        Assert.That(Find(loaded.Document.Diagnostics, "LOAD001"), Is.Null);
    }

    /// <summary>Relative paths from sub folders.</summary>
    [TestCase("sub/page.html", "style.css", "sub/style.css")]
    [TestCase("sub/page.html", "../root.css", "root.css")]
    [TestCase("sub/page.html", "./style.css", "sub/style.css")]
    [TestCase("sub/deep/page.html", "../../top.css", "top.css")]
    public void RelativePathsFromSubFolders(string page, string href, string resolved)
    {
        var loader = new MemoryLoader()
            .Add(page, $"<html><head><link rel=\"stylesheet\" href=\"{href}\"></head><body></body></html>")
            .Add(resolved, "p{color:red}");
        LoadedDocument loaded = Load(loader, page);
        Assert.That(loaded.Stylesheets.Count, Is.EqualTo(1), resolved);
        Assert.That(loaded.Document.Diagnostics.Items.Count(d => d.Code == "LOAD001"), Is.EqualTo(0));
    }

    /// <summary>Leading slash is root.</summary>
    [Test]
    public void LeadingSlashIsRoot()
    {
        var loader = new MemoryLoader()
            .Add("sub/page.html", """
                <html><head><link rel="stylesheet" href="/main.css"></head><body></body></html>
                """)
            .Add("main.css", "p{color:red}");
        LoadedDocument loaded = Load(loader, "sub/page.html");
        Assert.That(loaded.Stylesheets.Count, Is.EqualTo(1));
    }

    /// <summary>URL in external stylesheet is relative to that stylesheet.</summary>
    [Test]
    public void UrlInExternalStylesheetIsRelativeToThatStylesheet()
    {
        var loader = new MemoryLoader()
            .Add("pages/index.html", """
                <html><head><link rel="stylesheet" href="../css/main.css"></head><body><p>x</p></body></html>
                """)
            .Add("css/main.css", "p{background:url(images/bg.png)}");
        LoadedDocument loaded = Load(loader, "pages/index.html");
        Assert.That(DeclarationValue(loaded.Stylesheets[0], 0, 0), Does.Contain("css/images/bg.png"));
    }

    /// <summary>URL in style element is relative to the page.</summary>
    [Test]
    public void UrlInStyleElementIsRelativeToThePage()
    {
        var loader = new MemoryLoader()
            .Add("pages/index.html", """
                <html><head><style>p{background:url(pic.png)}</style></head><body><p>x</p></body></html>
                """);
        LoadedDocument loaded = Load(loader, "pages/index.html");
        Assert.That(DeclarationValue(loaded.Stylesheets[0], 0, 0), Does.Contain("pages/pic.png"));
    }

    /// <summary>Missing page shows not found document.</summary>
    [Test]
    public void MissingPageShowsNotFoundDocument()
    {
        LoadedDocument loaded = Load(new MemoryLoader(), "gone.html");
        Assert.That(loaded.Document.Body.TextContent, Does.Contain("gone.html"));
        Diagnostic diagnostic = Find(loaded.Document.Diagnostics, "LOAD001");
        Assert.That(diagnostic, Is.Not.Null);
        Assert.That(diagnostic.Severity, Is.EqualTo(DiagnosticSeverity.Error));
        Assert.That(diagnostic.Message, Is.EqualTo("page 'gone.html' not found"));
        Assert.That(diagnostic.Hint, Is.EqualTo("paths start at the ui folder"));
        Assert.That(diagnostic.Source, Is.EqualTo("gone.html"));
        Assert.That(diagnostic.Line, Is.EqualTo(1));
    }

    /// <summary>Missing page path is escaped.</summary>
    [Test]
    public void MissingPagePathIsEscaped()
    {
        LoadedDocument loaded = Load(new MemoryLoader(), "<script>x</script>");
        Assert.That(loaded.Document.Body.TextContent, Does.Contain("<script>x</script>"));
        Assert.That(loaded.Document.GetElementById("x"), Is.Null);
    }

    /// <summary>Missing stylesheet reports link location.</summary>
    [Test]
    public void MissingStylesheetReportsLinkLocation()
    {
        var loader = new MemoryLoader()
            .Add("sub/page.html", """
                <html>
                <head>
                <link rel="stylesheet" href="missing.css">
                </head>
                <body></body>
                </html>
                """);
        LoadedDocument loaded = Load(loader, "sub/page.html");
        Diagnostic diagnostic = Find(loaded.Document.Diagnostics, "LOAD001");
        Assert.That(diagnostic, Is.Not.Null);
        Assert.That(diagnostic.Message, Is.EqualTo("stylesheet 'sub/missing.css' not found"));
        Assert.That(diagnostic.Hint, Is.EqualTo("check the href of <link>"));
        Assert.That(diagnostic.Source, Is.EqualTo("sub/page.html"));
        Assert.That(diagnostic.Line, Is.EqualTo(3));
        Assert.That(diagnostic.Column, Is.GreaterThan(0));
        Assert.That(loaded.Stylesheets, Is.Empty);
    }

    /// <summary>Link without href reports error.</summary>
    [TestCase("<link rel=\"stylesheet\">")]
    [TestCase("<link rel=\"stylesheet\" href=\"\">")]
    [TestCase("<link rel=\"stylesheet\" href=\"   \">")]
    public void LinkWithoutHrefReportsError(string link)
    {
        var loader = new MemoryLoader()
            .Add("index.html", $"<html><head>{link}</head><body></body></html>");
        LoadedDocument loaded = Load(loader, "index.html");
        Diagnostic diagnostic = Find(loaded.Document.Diagnostics, "LOAD001");
        Assert.That(diagnostic, Is.Not.Null);
        Assert.That(diagnostic.Message, Is.EqualTo("link without href"));
        Assert.That(diagnostic.Hint, Is.EqualTo("check the href of <link>"));
    }

    /// <summary>Web stylesheet warns and is not loaded.</summary>
    [Test]
    public void WebStylesheetWarnsAndIsNotLoaded()
    {
        var loader = new MemoryLoader()
            .Add("index.html", """
                <html><head><link rel="stylesheet" href="https://example.invalid/x.css"></head><body></body></html>
                """)
            .Add("https://example.invalid/x.css", "p{color:red}");
        LoadedDocument loaded = Load(loader, "index.html");
        Diagnostic diagnostic = Find(loaded.Document.Diagnostics, "LOAD003");
        Assert.That(diagnostic, Is.Not.Null);
        Assert.That(diagnostic.Severity, Is.EqualTo(DiagnosticSeverity.Warning));
        Assert.That(diagnostic.Message, Is.EqualTo("stylesheets from the web are not loaded"));
        Assert.That(diagnostic.Hint, Is.EqualTo("save the file next to the page"));
        Assert.That(loaded.Stylesheets, Is.Empty);
    }

    /// <summary>Media on link warns but still applies.</summary>
    [Test]
    public void MediaOnLinkWarnsButStillApplies()
    {
        var loader = new MemoryLoader()
            .Add("index.html", """
                <html><head><link rel="stylesheet" media="print" href="a.css"></head><body></body></html>
                """)
            .Add("a.css", "p{color:red}");
        LoadedDocument loaded = Load(loader, "index.html");
        Diagnostic diagnostic = Find(loaded.Document.Diagnostics, "LOAD004");
        Assert.That(diagnostic, Is.Not.Null);
        Assert.That(diagnostic.Message, Is.EqualTo("media attribute is not supported"));
        Assert.That(diagnostic.Hint, Is.EqualTo("use @media inside the stylesheet"));
        Assert.That(loaded.Stylesheets.Count, Is.EqualTo(1));
    }

    /// <summary>Media on style warns but still applies.</summary>
    [Test]
    public void MediaOnStyleWarnsButStillApplies()
    {
        var loader = new MemoryLoader()
            .Add("index.html", """
                <html><head><style media="print">p{color:red}</style></head><body></body></html>
                """);
        LoadedDocument loaded = Load(loader, "index.html");
        Diagnostic diagnostic = Find(loaded.Document.Diagnostics, "LOAD004");
        Assert.That(diagnostic, Is.Not.Null);
        Assert.That(loaded.Stylesheets.Count, Is.EqualTo(1));
    }

    /// <summary>Same address twice is read once but applied twice.</summary>
    [Test]
    public void SameAddressTwiceIsReadOnceButAppliedTwice()
    {
        var loader = new CountingLoader()
            .Add("index.html", """
                <html><head>
                <link rel="stylesheet" href="a.css">
                <link rel="stylesheet" href="./a.css">
                </head><body></body></html>
                """)
            .Add("a.css", "p{color:red}");
        LoadedDocument loaded = Load(loader, "index.html");
        Assert.That(loaded.Stylesheets.Count, Is.EqualTo(2));
        Assert.That(((CountingLoader)loader).Reads("a.css"), Is.EqualTo(1));
    }

    /// <summary>Style error keeps page line numbers.</summary>
    [Test]
    public void StyleErrorKeepsPageLineNumbers()
    {
        var loader = new MemoryLoader()
            .Add("index.html", """
                <html><head><style>
                p{color:red}
                :hober{color:blue}
                </style></head><body></body></html>
                """);
        LoadedDocument loaded = Load(loader, "index.html");
        Diagnostic diagnostic = loaded.Document.Diagnostics.Items.FirstOrDefault(d => d.Line >= 3);
        Assert.That(diagnostic, Is.Not.Null);
        Assert.That(diagnostic.Line, Is.EqualTo(3));
        Assert.That(diagnostic.Source, Is.EqualTo("index.html"));
    }

    /// <summary>External CSS error uses stylesheet source and line.</summary>
    [Test]
    public void ExternalCssErrorUsesStylesheetSourceAndLine()
    {
        var loader = new MemoryLoader()
            .Add("index.html", """
                <html><head><link rel="stylesheet" href="a.css"></head><body></body></html>
                """)
            .Add("a.css", "p{color:red}\n:hober{color:blue}");
        LoadedDocument loaded = Load(loader, "index.html");
        Diagnostic diagnostic = loaded.Document.Diagnostics.Items.FirstOrDefault(d => d.Line == 2);
        Assert.That(diagnostic, Is.Not.Null);
        Assert.That(diagnostic.Source, Is.EqualTo("a.css"));
    }

    /// <summary>Relative href from root page stays at root.</summary>
    [Test]
    public void RelativeHrefFromRootPageStaysAtRoot()
    {
        var loader = new MemoryLoader()
            .Add("index.html", """
                <html><head><link rel="stylesheet" href="css/a.css"></head><body></body></html>
                """)
            .Add("css/a.css", "p{color:red}");
        LoadedDocument loaded = Load(loader, "index.html");
        Assert.That(loaded.Stylesheets.Count, Is.EqualTo(1));
        Assert.That(Find(loaded.Document.Diagnostics, "LOAD001"), Is.Null);
    }

    /// <summary>Dot segments are folded in order.</summary>
    [Test]
    public void DotSegmentsAreFoldedInOrder()
    {
        var loader = new MemoryLoader();
        Assert.That(loader.Resolve("a/b/page.html", "../c/./d.css"), Is.EqualTo("a/c/d.css"));
        Assert.That(loader.Resolve("a/b/page.html", "./x.css"), Is.EqualTo("a/b/x.css"));
        Assert.That(loader.Resolve("page.html", "../x.css"), Is.EqualTo("x.css"));
        Assert.That(loader.Resolve("a/b/page.html", "/root.css"), Is.EqualTo("root.css"));
        Assert.That(loader.Resolve("a/b/page.html", "../../x.css"), Is.EqualTo("x.css"));
    }

    /// <summary>Binary resource round trips.</summary>
    [Test]
    public void BinaryResourceRoundTrips()
    {
        var loader = new MemoryLoader().Add("data.bin", new byte[] { 0, 1, 255 });
        Assert.That(loader.TryReadBytes("data.bin", out byte[] bytes), Is.True);
        Assert.That(bytes, Is.EqualTo(new byte[] { 0, 1, 255 }));
        Assert.That(loader.TryReadText("missing.bin", out _), Is.False);
        Assert.That(loader.TryReadBytes("missing.bin", out _), Is.False);
    }

    /// <summary>Seeded fuzz: page Variants Complete - never throws and stays bounded.</summary>
    [Test]
    public void SeededFuzzPageVariantsComplete()
    {
        var random = new SeededRandom(1234);
        string[] fragments =
        [
            "<p>x</p>", "<link rel=\"stylesheet\" href=\"a.css\">", "<style>p{color:red}</style>",
            "<link rel=\"stylesheet\" media=\"print\" href=\"missing.css\">", "<div>", "</div>",
            "<style>:hober{x:1}</style>", "<link rel=\"icon\" href=\"i.ico\">", "&amp;", "<a href=\"#\">x</a>",
            "<link>", "", "\n"
        ];
        for (int i = 0; i < 250; i++)
        {
            var page = new StringBuilder("<html><head>");
            int count = random.Next(0, fragments.Length * 2);
            for (int j = 0; j < count; j++) page.Append(fragments[random.Next(fragments.Length)]);
            page.Append("</head><body></body></html>");
            var loader = new MemoryLoader().Add("index.html", page.ToString()).Add("a.css", "p{color:red}");
            LoadedDocument loaded = Load(loader, "index.html");
            Assert.That(loaded, Is.Not.Null);
            Assert.That(loaded.Document, Is.Not.Null);
            Assert.That(loaded.Stylesheets, Is.Not.Null);
        }
    }

    /// <summary>Load test thousands of stylesheets and rules complete.</summary>
    [Test]
    public void LoadTestThousandsOfStylesheetsAndRulesComplete()
    {
        var loader = new MemoryLoader();
        var page = new StringBuilder("<html><head>");
        for (int i = 0; i < 2000; i++)
        {
            string href = $"s{i % 50}.css";
            page.Append(CultureInfo.InvariantCulture, $"<link rel=\"stylesheet\" href=\"{href}\">");
            if (i % 100 == 0) page.Append("<style>p{color:red}</style>");
        }
        page.Append("</head><body></body></html>");
        loader.Add("index.html", page.ToString());
        for (int f = 0; f < 50; f++)
        {
            var css = new StringBuilder();
            for (int r = 0; r < 40; r++) css.Append(CultureInfo.InvariantCulture, $"p{{color:red}}{Environment.NewLine}");
            loader.Add($"s{f}.css", css.ToString());
        }
        LoadedDocument loaded = Load(loader, "index.html");
        Assert.That(loaded.Stylesheets.Count, Is.EqualTo(2020));
        Assert.That(loaded.Stylesheets.Sum(s => s.Rules.Count), Is.EqualTo(2000 * 40 + 20));
    }

    private sealed class CountingLoader : MemoryLoader
    {
        /// <summary>Read counts per path.</summary>
        private readonly Dictionary<string, int> reads = new(StringComparer.Ordinal);

        /// <summary>Try read text.</summary>
        public override bool TryReadText(string path, out string text)
        {
            reads[path] = reads.TryGetValue(path, out int count) ? count + 1 : 1;
            return base.TryReadText(path, out text);
        }

        public int Reads(string path) => reads.TryGetValue(path, out int count) ? count : 0;
    }

    [Test] public void StylesInsideATemplateAreNotApplied()
    {
        var loader = new MemoryLoader().Add("a.css", "b { color: red }").Add("t.html", "<html><head><title>t</title><style>i { color: red }</style></head><body><template><style>p { color: red }</style><link rel=stylesheet href=a.css></template></body></html>");
        Assert.AreEqual(1, Load(loader, "t.html").Stylesheets.Count);
    }

    /// <summary>Attributes that name nothing are reported.</summary>
    [TestCase("<button commandfor=nope command=show-modal>x</button>", "names no element")]
    [TestCase("<button commandfor='#sure' command=show-modal>x</button>", "names no element")]
    [TestCase("<button commandfor=box command=show-modal>x</button>", "not a <dialog>")]
    [TestCase("<label for=box>x</label>", "not an <input>")]
    [TestCase("<button data-nav-left='#nope'>x</button>", "names no element")]
    [TestCase("<button commandfor=sure data-nav-left='#box' data-nav-right=none>x</button>", null)]
    public void AttributesThatNameNothingAreReported(string body, string expected)
    {
        var loader = new MemoryLoader().Add("t.html", $"<!doctype html><html><head><title>t</title></head><body>{body}<div id=box></div><dialog id=sure></dialog></body></html>");
        var found = Find(UiPage.Load("t.html", loader, new NoImages()).Diagnostics, "HTML008");
        if (expected == null) Assert.IsNull(found);
        else StringAssert.Contains(expected, found?.Message);
    }
}
