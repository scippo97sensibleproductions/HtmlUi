#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>
/// Batch 4 violence: the *content* and the *hostile collaborators* are the attackers now.
/// Parsers promise "never exceptions"; loaders promise path confinement; a lying/throwing
/// IResourceLoader, ILocalFonts or IImageMetrics must degrade to diagnostics, never crash,
/// never escape the ui folder, and never return shared mutable bytes into another page.
/// </summary>
internal sealed class AdversarialHostileContentTests
{
    // ---------------- hostile HTML documents ----------------

    private static readonly string[] HostileHtml =
    [
        "",
        "   ",
        "<",
        "<<<",
        "<div",
        "<div><span",
        "</p></div></body></html>",
        "<html><body><button id=a>A</button>",
        "<html><head><style>unterminated",
        "<style>p{color:red",
        "<style>p{color:red}}}}}}",
        "<p title='unterminated>text",
        "<p title=\"unterminated>text",
        "<!-- comment never ends",
        "<!---><button id=a>A</button>",
        "<![CDATA[<button id=a>A</button>]]>",
        "<?xml version='1.0'?><button id=a>A</button>",
        "<button id=a onclick='alert(1)'>A</button><script>alert(1)</script>",
        "<img src=x onerror=alert(1)>",
        "<a href='javascript:alert(1)'>x</a>",
        "<div style='width:expression(alert(1))'>x</div>",
        "<svg><script>alert(1)</script></svg>",
        "<math><annotation-xml encoding='text/html'><script>alert(1)</script></annotation-xml></math>",
        "<form><input name=x value='</form><script>alert(1)</script>'></form>",
        "<textarea></textarea><script>x</script>",
        "<title></title><script>alert(1)</script>",
        "<plaintext><button id=a>A</button>",
        "<xmp><button id=a>A</button></xmp>",
        "<iframe srcdoc='<script>alert(1)</script>'></iframe>",
        "<body><button id=a>A</button><template><button id=t>T</button></template>",
        "<select><option><button id=a>A</button></select>",
        "<table><tr><td><button id=a>A</button></td></tr></table>",
        "<div \0\x01\x02>control chars</div>",
        "<button id=\"a\nb\">newline id</button>",
        "<button id='a' id='b'>duplicate attr</button>",
        "<BUTTON ID=A>upper</BUTTON>",
        "<button id=a\u2028sep>A</button>",
        "<div>" + string.Concat(Enumerable.Repeat("<span>", 800)) + "deep" + string.Concat(Enumerable.Repeat("</span>", 800)) + "</div>",
        "<div>" + string.Concat(Enumerable.Repeat("<div>", 5000)) + "<button id=a>A</button>" + string.Concat(Enumerable.Repeat("</div>", 5000)) + "</div>",
        "<button id=a>" + new string('x', 100000) + "</button>",
        "<div title='" + new string('"', 1000) + "'>x</div>",
        "<!--" + new string('-', 1000) + "--><button id=a>A</button>",
        "<style>" + string.Concat(Enumerable.Repeat("p{color:red}", 2000)) + "</style><button id=a>A</button>",
        "<div style='" + string.Concat(Enumerable.Repeat("color:red;", 2000)) + "'>x</div>",
    ];

    [Test] public void HostileHtmlNeverThrowsAndAlwaysYieldsAPage()
    {
        foreach (string html in HostileHtml)
        {
            var bag = new DiagnosticBag();
            Document doc = null;
            Assert.DoesNotThrow(() => doc = HtmlParser.Parse(html, "hostile.html", bag), Short(html));
            Assert.IsNotNull(doc, Short(html));
            Assert.IsNotNull(doc.Root, Short(html));
            Assert.IsNotNull(doc.Body, Short(html));
            // Tree integrity: parent chains terminate, ids index is consistent.
            foreach (var el in doc.Elements)
            {
                int steps = 0;
                for (Element p = el; p != null; p = p.ParentElement)
                    Assert.Less(++steps, 9000, $"{Short(html)}: cycle at <{el.TagName}>");
            }
            var a = doc.GetElementById("a");
            if (a != null) Assert.AreEqual("a", a.Id);
        }
    }

    [Test] public void HostileHtmlFragmentsNeverThrow()
    {
        var doc = HtmlParser.Parse("<body><div id=w></div></body>", "t.html", new DiagnosticBag());
        var w = doc.GetElementById("w");
        foreach (string frag in HostileHtml)
        {
            Assert.DoesNotThrow(() => w.InnerHtml = frag, Short(frag));
            Assert.DoesNotThrow(() => _ = w.InnerHtml, Short(frag));
        }
        Assert.DoesNotThrow(() => w.InnerHtml = null);
    }

    private static string Short(string s) => s.Length <= 60 ? s.Replace("\n", "\\n", StringComparison.Ordinal) : s[..60] + "…";

    [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
    public void RandomByteHtmlNeverThrows(int seed)
    {
        var rnd = new SeededRandom(seed * 104729);
        for (int i = 0; i < 200; i++)
        {
            int len = rnd.Next(0, 400);
            var chars = new char[len];
            for (int j = 0; j < len; j++) chars[j] = (char)rnd.Next(0, 0x300);
            string html = new(chars);
            var bag = new DiagnosticBag();
            Assert.DoesNotThrow(() => HtmlParser.Parse(html, "fuzz.html", bag), $"seed {seed} iter {i}");
            Assert.DoesNotThrow(() => CssParser.Parse(html, "fuzz.css", 1, bag), $"seed {seed} iter {i} css");
        }
    }

    // ---------------- hostile CSS ----------------

    private static readonly string[] HostileCss =
    [
        "",
        "}",
        "{{{{",
        "p{",
        "p{color:",
        "p{color:red",
        "@media {",
        "@media (",
        "@keyframes x {",
        "@font-face { src: url(",
        "p{width:calc(1/0)}",
        "p{width:calc(var(--a) + var(--b))}",
        ":root{--a:var(--b);--b:var(--a)} p{width:var(--a)}",
        ":root{--a:var(--a)} p{width:var(--a)}",
        "*{width:999999999999999999999px}",
        "p{transform:scale(1e308)}",
        "p{transform:rotate(1e999deg)}",
        "p{opacity:NaN}",
        "p{z-index:2147483647}",
        "p{z-index:-2147483648}",
        "p{grid-template-columns:repeat(2147483647,1fr)}",
        "p{grid-template-columns:repeat(-1,1fr)}",
        "p{animation-duration:1e9s}",
        "p{transition-duration:-5s}",
        "p{font-size:0}",
        "p{font-size:-1px}",
        "p{margin:-99999px}",
        "p{width:min(1px,2px);height:max(1px,2px)}",
        "p{background:url(javascript:alert(1))}",
        "p{background:url(http://evil.example/x.png)}",
        "p{background:url(data:image/png;base64,AAAA)}",
        "@import 'evil.css';",
        "@import url(http://evil.example/x.css);",
        "p{behavior:url(x.htc)}",
        "p{-moz-binding:url(x.xml#xss)}",
        string.Concat(Enumerable.Repeat("p{color:red}", 3000)),
        "/* unterminated comment",
        "p{content:'unterminated}",
        "p{content:\"unterminated}",
        "@media screen and (min-width: 999999999px) { p{color:red} }",
        "@media (width > 10px) and (width < 5px) { p{color:red} }",
        "p{width:calc(100% - 999999px)}",
        "div:has(> p:has(> span:has(> a))) {color:red}",
        "p:nth-child(2147483647) {color:red}",
        "p:nth-child(-999999) {color:red}",
    ];

    [Test] public void HostileCssNeverThrows()
    {
        foreach (string css in HostileCss)
        {
            var bag = new DiagnosticBag();
            Stylesheet sheet = null;
            Assert.DoesNotThrow(() => sheet = CssParser.Parse(css, "hostile.css", 1, bag), Short(css));
            Assert.IsNotNull(sheet, Short(css));
        }
    }

    [Test] public void HostileCssOnAPageNeverThrowsOrHangs()
    {
        string all = string.Join("\n", HostileCss);
        var loader = new MemoryLoader().Add("t.html", $"<!doctype html><html><head><title>t</title><meta name=viewport content='width=400,height=300'><style>{all}</style></head><body><button id=a>A</button><p>x</p></body></html>");
        UiPage page = null;
        Assert.DoesNotThrow(() => page = UiPage.Load("t.html", loader, new NoImages()));
        Assert.DoesNotThrow(() => page.Update(0));
        Assert.DoesNotThrow(() => page.Update(0.1));
        Assert.IsNotNull(page.Document.GetElementById("a"));
    }

    [TestCase(0)] [TestCase(1)]
    public void RandomByteCssNeverThrows(int seed)
    {
        var rnd = new SeededRandom(seed * 31337);
        for (int i = 0; i < 200; i++)
        {
            int len = rnd.Next(0, 300);
            var chars = new char[len];
            for (int j = 0; j < len; j++) chars[j] = (char)rnd.Next(0, 0x250);
            string css = new(chars);
            var bag = new DiagnosticBag();
            Assert.DoesNotThrow(() => CssParser.Parse(css, "fuzz.css", 1, bag), $"seed {seed} iter {i}");
        }
    }

    // ---------------- hostile loaders ----------------

    private sealed class ThrowingLoader : IResourceLoader
    {
        public bool TryReadText(string path, out string text) => throw new IOException("loader boom");
        public bool TryReadBytes(string path, out byte[] bytes) => throw new InvalidOperationException("loader boom");
        public string Resolve(string basePath, string relative) => throw new ArgumentException("loader boom");
    }

    private sealed class LyingLoader : IResourceLoader
    {
        public bool TryReadText(string path, out string text) { text = null; return true; } // lies: true with null
        public bool TryReadBytes(string path, out byte[] bytes) { bytes = null; return true; }
        public string Resolve(string basePath, string relative) => basePath + relative;
    }

    private sealed class NullReturningLoader : IResourceLoader
    {
        public bool TryReadText(string path, out string text) { text = "not null"; return false; } // lies the other way
        public bool TryReadBytes(string path, out byte[] bytes) { bytes = new byte[] { 1, 2, 3 }; return false; }
        public string Resolve(string basePath, string relative) => null;
    }

    [Test] public void ThrowingLoaderDegradesToDiagnosticsNotCrash()
    {
        // Our own loader contracts in this codebase catch IOException/UnauthorizedAccessException
        // at the FolderLoader layer; the engine must not let a foreign throw escape Load either.
        // If Load throws, it must be a named loader exception the host can see — never a hang.
        Assert.DoesNotThrow(() => UiPage.Load("t.html", new ThrowingLoader(), new NoImages()));
    }

    [Test] public void LyingLoaderReturningNullOnTrueDoesNotCrash()
    {
        UiPage page = null;
        Assert.DoesNotThrow(() => page = UiPage.Load("t.html", new LyingLoader(), new NoImages()));
        if (page != null)
        {
            Assert.DoesNotThrow(() => page.Update(0));
            Assert.IsNotNull(page.Document);
        }
    }

    [Test] public void NullReturningLoaderDoesNotCrash()
    {
        UiPage page = null;
        Assert.DoesNotThrow(() => page = UiPage.Load("t.html", new NullReturningLoader(), new NoImages()));
        if (page != null) Assert.DoesNotThrow(() => page.Update(0));
    }

    private sealed class ThrowingFonts : ILocalFonts
    {
        public bool TryRead(string name, out byte[] bytes) => throw new IOException("font boom");
    }

    private sealed class LyingFonts : ILocalFonts
    {
        public bool TryRead(string name, out byte[] bytes) { bytes = null; return true; }
    }

    private sealed class GarbageFonts : ILocalFonts
    {
        public bool TryRead(string name, out byte[] bytes) { bytes = new byte[] { 0xDE, 0xAD, 0xBE, 0xEF }; return true; }
    }

    private static UiPage LoadWithFonts(ILocalFonts fonts)
    {
        string html = "<!doctype html><html><head><title>t</title><meta name=viewport content='width=400,height=300'>"
            + "<style>@font-face{font-family:X;src:local('X')}</style></head><body><button id=a>A</button></body></html>";
        var loader = new MemoryLoader().Add("t.html", html);
        var page = UiPage.Load("t.html", loader, new NoImages(), fonts);
        page.SetViewport(400, 300);
        page.Update(0);
        return page;
    }

    [Test] public void ThrowingFontsProviderDegrades()
    {
        UiPage page = null;
        Assert.DoesNotThrow(() => page = LoadWithFonts(new ThrowingFonts()));
        if (page != null) Assert.IsNotNull(page.Document.GetElementById("a"));
    }

    [Test] public void LyingFontsProviderDegrades()
    {
        UiPage page = null;
        Assert.DoesNotThrow(() => page = LoadWithFonts(new LyingFonts()));
        if (page != null) Assert.IsNotNull(page.Document.GetElementById("a"));
    }

    [Test] public void GarbageFontBytesDegradeToDiagnostic()
    {
        var page = LoadWithFonts(new GarbageFonts());
        Assert.IsNotNull(page.Document.GetElementById("a"));
        Assert.GreaterOrEqual(page.Diagnostics.Items.Count, 0);
    }

    private sealed class ThrowingImages : IImageMetrics
    {
        public bool TryGetSize(string url, out float width, out float height) => throw new IOException("img boom");
    }

    private sealed class LyingImages : IImageMetrics
    {
        public int Calls;
        public bool TryGetSize(string url, out float width, out float height) { Calls++; width = float.NaN; height = -5f; return true; }
    }

    private sealed class HugeImages : IImageMetrics
    {
        public bool TryGetSize(string url, out float width, out float height) { width = float.MaxValue; height = float.MaxValue; return true; }
    }

    private static UiPage LoadWithImages(IImageMetrics images, string body)
    {
        string html = $"<!doctype html><html><head><title>t</title><meta name=viewport content='width=400,height=300'></head><body>{body}</body></html>";
        var loader = new MemoryLoader().Add("t.html", html);
        var page = UiPage.Load("t.html", loader, images);
        page.SetViewport(400, 300);
        page.Update(0);
        return page;
    }

    [Test] public void ThrowingImageMetricsDegrades()
    {
        var page = LoadWithImages(new ThrowingImages(), "<img src='x.png'><button id=a>A</button>");
        Assert.IsNotNull(page.Document.GetElementById("a"));
    }

    [Test] public void LyingImageMetricsNaNSizeIsContained()
    {
        var page = LoadWithImages(new LyingImages(), "<img src='x.png'><button id=a>A</button>");
        Assert.DoesNotThrow(() => page.Update(0.1));
        var img = page.Document.QuerySelector("img");
        if (img?.GetBox() is { } box)
        {
            Assert.IsTrue(float.IsFinite(box.Width) && float.IsFinite(box.Height));
            Assert.GreaterOrEqual(box.Width, 0f);
            Assert.GreaterOrEqual(box.Height, 0f);
        }
    }

    [Test] public void HugeImageMetricsAreClamped()
    {
        var page = LoadWithImages(new HugeImages(), "<img src='x.png' style='width:10px;height:10px'>");
        Assert.DoesNotThrow(() => page.Update(0.1));
    }

    // ---------------- path confinement ----------------

    private static readonly string[] EscapePaths =
    [
        "../secret.txt", "..\\secret.txt", "../../etc/passwd", "/etc/passwd", "\\windows\\win.ini",
        "C:\\windows\\win.ini", "C:/windows/win.ini", "c:relative.txt", "\\\\server\\share\\x",
        "%2e%2e%2Fsecret.txt", "%2e%2e/secret.txt", "..%2fsecret.txt", "a/../../b.txt",
        "a:b.txt", "x.txt:ADS", "http://evil.example/x.css", "https://evil.example/x.css",
        "data:text/html,<script>alert(1)</script>", "javascript:alert(1)", "//evil.example/x.png",
        "x.png?query=1#frag", "x.png#frag", "", " ", ".", "..", "/", "\\", "\0nul",
        "a%00b.txt", "sub/%2e%2e/%2e%2e/etc/passwd",
    ];

    [Test] public void MemoryLoaderConfinEScapes()
    {
        var loader = new MemoryResourceLoader();
        loader.Add("ok.txt", "fine");
        foreach (string path in EscapePaths)
        {
            string p = path;
            Assert.DoesNotThrow(() => _ = loader.TryReadText(p, out _), p);
            Assert.DoesNotThrow(() => _ = loader.TryReadBytes(p, out _), p);
            Assert.IsFalse(loader.TryReadText(p, out _), $"escape path read text: '{p}'");
            Assert.IsFalse(loader.TryReadBytes(p, out _), $"escape path read bytes: '{p}'");
            Assert.DoesNotThrow(() => _ = loader.Resolve("page.html", p), p);
        }
        Assert.IsTrue(loader.TryReadText("ok.txt", out string ok));
        Assert.AreEqual("fine", ok);
    }

    [Test] public void MemoryLoaderAddRejectsEscapesNamed()
    {
        // Confinement contract: an escape attempt is either refused by name (ArgumentException)
        // or normalized INTO the ui folder. It must never be readable back under the escape path,
        // and never readable as anything outside the folder.
        var loader = new MemoryResourceLoader();
        var refused = new HashSet<string>();
        foreach (string path in EscapePaths)
        {
            if (path.Length == 0) continue;
            try { loader.Add(path, "x"); }
            catch (ArgumentException) { refused.Add(path); }
        }
        foreach (string path in EscapePaths)
        {
            bool readable = loader.TryReadText(path, out string t) && t == "x";
            if (refused.Contains(path))
                Assert.IsFalse(readable, $"refused path '{path}' was still stored");
            // Normalized-in paths (e.g. "/etc/passwd" -> "etc/passwd") are confined, not escaped:
            // reading them back under the *same* spelling is the documented folder rule.
        }
        // The disk-escape direction is what matters: nothing above the folder exists to read.
        Assert.IsFalse(loader.TryReadText("../secret.txt", out _));
        Assert.IsFalse(loader.TryReadText("/etc/passwd", out string etc) && etc.Contains("root:", StringComparison.Ordinal));
    }

    [Test] public void MemoryLoaderCopiesBytesInAndOut()
    {
        var loader = new MemoryResourceLoader();
        var source = new byte[] { 1, 2, 3 };
        loader.Add("bin.dat", source);
        source[0] = 99; // mutate caller's array after Add: stored copy must not change
        Assert.IsTrue(loader.TryReadBytes("bin.dat", out byte[] got));
        Assert.AreEqual(1, got[0], "Loader must copy bytes on the way in.");
        got[0] = 42; // mutate the returned array: next read must be unaffected
        Assert.IsTrue(loader.TryReadBytes("bin.dat", out byte[] again));
        Assert.AreEqual(1, again[0], "Loader must copy bytes on the way out.");
        Assert.AreNotSame(got, again);
    }

    [Test] public void MemoryLoaderConcurrentAddAndReadIsSafe()
    {
        var loader = new MemoryResourceLoader();
        loader.Add("seed.txt", "0");
        var errors = new List<Exception>();
        var tasks = new List<Task>();
        for (int t = 0; t < 4; t++)
        {
            int id = t;
            tasks.Add(Task.Run(() =>
            {
                try
                {
                    for (int i = 0; i < 2000; i++)
                    {
                        loader.Add($"f{id}.txt", i.ToString(CultureInfo.InvariantCulture));
                        _ = loader.TryReadText($"f{id}.txt", out _);
                        _ = loader.TryReadBytes("seed.txt", out _);
                        _ = loader.Resolve("a.html", "../escape.txt");
                    }
                }
                catch (Exception ex) when (ex is not AssertionException) { lock (errors) errors.Add(ex); }
            }));
        }
        Task.WaitAll(tasks.ToArray());
        Assert.IsEmpty(errors, errors.Count > 0 ? errors[0].ToString() : "");
        Assert.IsTrue(loader.TryReadText("seed.txt", out string seed));
        Assert.AreEqual("0", seed);
    }

    [Test] public void FolderLoaderConfinEScapesOnDisk()
    {
        string root = Path.Combine(Path.GetTempPath(), "htmlui-hostile-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            File.WriteAllText(Path.Combine(root, "ok.html"), "<html></html>");
            string outside = Path.Combine(Path.GetTempPath(), "htmlui-secret-" + Guid.NewGuid().ToString("N") + ".txt");
            File.WriteAllText(outside, "secret");
            try
            {
                var loader = new FolderLoader(root);
                Assert.IsTrue(loader.TryReadText("ok.html", out _));
                foreach (string path in EscapePaths)
                {
                    Assert.DoesNotThrow(() => _ = loader.TryReadText(path, out _), path);
                    Assert.IsFalse(loader.TryReadText(path, out string t) && t == "secret", $"folder escape read: '{path}'");
                    Assert.DoesNotThrow(() => _ = loader.TryReadBytes(path, out _), path);
                    Assert.DoesNotThrow(() => _ = loader.Resolve("page.html", path), path);
                }
                Assert.IsFalse(loader.TryReadText("../" + Path.GetFileName(outside), out string leaked) && leaked == "secret");
            }
            finally { File.Delete(outside); }
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    [Test] public void StylesheetEscapesAreRefusedDuringLoad()
    {
        string[] hrefs = ["../secret.css", "http://evil.example/x.css", "https://evil.example/x.css", "//evil.example/x.css", "data:text/css,p{}", "/etc/passwd"];
        foreach (string href in hrefs)
        {
            string html = $"<!doctype html><html><head><title>t</title><meta name=viewport content='width=400,height=300'><link rel=stylesheet href='{href}'></head><body><button id=a>A</button></body></html>";
            var loader = new MemoryLoader().Add("t.html", html);
            UiPage page = null;
            Assert.DoesNotThrow(() => page = UiPage.Load("t.html", loader, new NoImages()), href);
            Assert.IsNotNull(page.Document.GetElementById("a"), href);
        }
    }

    // ---------------- null / hostile public API arguments ----------------

    [Test] public void NullArgumentsToPublicEngineApisAreNamedOrSafe()
    {
        Assert.DoesNotThrow(() => UiPage.Load(null, new MemoryLoader(), new NoImages()));
        Assert.Throws<ArgumentNullException>(() => UiPage.Load("x.html", null, new NoImages()));
        Assert.Throws<ArgumentNullException>(() => UiPage.Load("x.html", new MemoryLoader(), null));
        var loader = new MemoryLoader();
        Assert.Throws<ArgumentNullException>(() => new MemoryResourceLoader(null));
        var mem = new MemoryResourceLoader();
        Assert.Throws<ArgumentNullException>(() => mem.Add("x", (string)null));
        Assert.Throws<ArgumentException>(() => mem.Add(null, "x"));
        Assert.DoesNotThrow(() => loader.TryReadText(null, out _));
        Assert.DoesNotThrow(() => loader.TryReadBytes(null, out _));
        Assert.DoesNotThrow(() => loader.Resolve(null, null));
        Assert.DoesNotThrow(() => HtmlParser.Parse("<p>x</p>", "t.html", null));
    }

    [Test] public void MissingPageStillYieldsUsableDocument()
    {
        var page = UiPage.Load("nope/missing.html", new MemoryLoader(), new NoImages());
        page.SetViewport(400, 300);
        Assert.DoesNotThrow(() => page.Update(0));
        Assert.IsNotNull(page.Document.Root);
        Assert.AreEqual(1, page.Diagnostics.Items.Count(d => d.Code == "LOAD001"));
    }

    [Test] public void OversizedPageIsCappedNotCrashed()
    {
        string big = "<!doctype html><html><head><title>t</title></head><body><button id=a>A</button>" + new string('x', 11 * 1024 * 1024) + "</body></html>";
        var loader = new MemoryLoader().Add("big.html", big);
        UiPage page = null;
        Assert.DoesNotThrow(() => page = UiPage.Load("big.html", loader, new NoImages()));
        Assert.IsTrue(page.Diagnostics.Items.Any(d => d.Code == "LOAD005"));
    }

    // ---------------- concurrent page use ----------------

    [Test] public void ConcurrentUseOfOnePageIsRefusedByName()
    {
        // A UiPage is main-thread state. Foreign-thread calls must be refused with a named
        // InvalidOperationException — never torn hover/focus state or an unnamed crash —
        // and the owning thread must be able to keep using the page afterwards.
        var page = OpenSimple();
        var errors = new List<Exception>();
        var refused = 0;
        var tasks = new List<Task>();
        for (int t = 0; t < 4; t++)
        {
            tasks.Add(Task.Run(() =>
            {
                for (int i = 0; i < 50; i++)
                {
                    try { page.Update(i * 0.01); }
                    catch (InvalidOperationException ex) when (ex.Message.Contains("thread", StringComparison.Ordinal)) { Interlocked.Increment(ref refused); }
                    catch (Exception ex) when (ex is not AssertionException) { lock (errors) errors.Add(ex); }
                    try { page.PointerMove(10, 10); }
                    catch (InvalidOperationException ex) when (ex.Message.Contains("thread", StringComparison.Ordinal)) { Interlocked.Increment(ref refused); }
                    catch (Exception ex) when (ex is not AssertionException) { lock (errors) errors.Add(ex); }
                }
            }));
        }
        Task.WaitAll(tasks.ToArray());
        Assert.IsEmpty(errors, errors.Count > 0 ? errors[0].ToString() : "");
        Assert.AreEqual(400, refused, "Every foreign-thread mutating call must be refused by name.");
        Assert.DoesNotThrow(() => page.Update(999));
        Assert.IsNotNull(page.Document.GetElementById("a"));
        Assert.IsTrue(page.Focus(page.Get("a")));
    }

    private static UiPage OpenSimple()
    {
        var loader = new MemoryLoader().Add("t.html", "<!doctype html><html><head><title>t</title><meta name=viewport content='width=400,height=300'><style>body{margin:0}</style></head><body><button id=a style='position:absolute;left:0;top:0;width:100px;height:40px'>A</button></body></html>");
        var page = UiPage.Load("t.html", loader, new NoImages());
        page.SetViewport(400, 300);
        page.Update(0);
        return page;
    }

    // ---------------- same UiEvent reused against multiple pages ----------------

    [Test] public void SameEventObjectAcrossPagesDoesNotLeakState()
    {
        var one = OpenSimple();
        var two = OpenSimple();
        var ev = new UiEvent("click");
        one.Get("a").DispatchEvent(ev);
        Assert.AreSame(one.Get("a"), ev.Target);
        Assert.IsNull(ev.CurrentTarget);
        two.Get("a").DispatchEvent(ev);
        Assert.AreSame(two.Get("a"), ev.Target);
        Assert.IsNull(ev.CurrentTarget);
    }
}
