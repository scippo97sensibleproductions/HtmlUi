using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Text;

namespace HtmlUi.Tests.Engine;

/// <summary>Covers source order, fallback registration and diagnostics for page fonts.</summary>
[TestFixture]
internal class FontLoaderTests
{
    private sealed class FakeLoader
    {
        /// <summary>In-memory files keyed by exact path.</summary>
        private readonly Dictionary<string, byte[]> _files = new(StringComparer.Ordinal);
        /// <summary>Bytes Reads.</summary>
        public int BytesReads { get; private set; }
        public void Add(string path, byte[] bytes) => _files[path] = bytes;
        public static bool TryReadText(string path, out string text) { text = null; return false; }
        /// <summary>Try read bytes.</summary>
        public bool TryReadBytes(string path, out byte[] bytes)
        {
            BytesReads++;
            return _files.TryGetValue(path, out bytes);
        }
        public static string Resolve(string basePath, string relative) => relative;
    }

    private sealed class FakeLocalFonts
    {
        /// <summary>In-memory files keyed case-insensitively by path.</summary>
        private readonly Dictionary<string, byte[]> _files = new(StringComparer.OrdinalIgnoreCase);
        /// <summary>Names read so far, in order.</summary>
        private readonly List<string> _readNames = new();
        /// <summary>Reads.</summary>
        public int Reads => _readNames.Count;
        /// <summary>Read for.</summary>
        public bool ReadFor(string name) => _readNames.Contains(name);
        public void Add(string name, byte[] bytes) => _files[name] = bytes;
        /// <summary>Try read.</summary>
        public bool TryRead(string name, out byte[] bytes)
        {
            _readNames.Add(name);
            return _files.TryGetValue(name, out bytes);
        }
    }

    // The Engine assembly hides its loader types from this test assembly, so its resource
    // contract is satisfied through a runtime proxy around the plain fake.
    private class ResourceLoaderProxy : DispatchProxy
    {
        private FakeLoader _fake;
        /// <summary>Create.</summary>
        public static object Create(FakeLoader fake, Type interfaceType)
        {
            object proxy = Create(interfaceType, typeof(ResourceLoaderProxy));
            ((ResourceLoaderProxy)proxy)._fake = fake;
            return proxy;
        }
        /// <summary>Dispatches the fake call and records it.</summary>
        protected override object Invoke(MethodInfo targetMethod, object[] args)
        {
            switch (targetMethod.Name)
            {
                case "TryReadText":
                    string path = (string)args[0];
                    bool textOk = FakeLoader.TryReadText(path, out string text);
                    args[1] = text;
                    return textOk;
                case "TryReadBytes":
                    string bytesPath = (string)args[0];
                    bool bytesOk = _fake.TryReadBytes(bytesPath, out byte[] bytes);
                    args[1] = bytes;
                    return bytesOk;
                case "Resolve":
                    return FakeLoader.Resolve((string)args[0], (string)args[1]);
                default:
                    throw new NotSupportedException(targetMethod.Name);
            }
        }
    }

    // The internal local-fonts contract is satisfied the same way, around the plain fake.
    private class LocalFontsProxy : DispatchProxy
    {
        private FakeLocalFonts _fake;
        /// <summary>Create.</summary>
        public static object Create(FakeLocalFonts fake, Type interfaceType)
        {
            object proxy = Create(interfaceType, typeof(LocalFontsProxy));
            ((LocalFontsProxy)proxy)._fake = fake;
            return proxy;
        }
        /// <summary>Dispatches the fake call and records it.</summary>
        protected override object Invoke(MethodInfo targetMethod, object[] args)
        {
            if (targetMethod.Name == "TryRead")
            {
                string name = (string)args[0];
                bool ok = _fake.TryRead(name, out byte[] bytes);
                args[1] = bytes;
                return ok;
            }
            throw new NotSupportedException(targetMethod.Name);
        }
    }

    private sealed class FontLoaderHandle
    {
        private readonly object _instance;
        private readonly MethodInfo _load;
        /// <summary>Font loader handle.</summary>
        internal FontLoaderHandle(object instance)
        {
            _instance = instance;
            _load = instance.GetType().GetMethod("Load", BindingFlags.Public | BindingFlags.Instance);
        }
        /// <summary>Load.</summary>
        public FontLibrary Load(IEnumerable<Stylesheet> sheets) => (FontLibrary)_load.Invoke(_instance, [sheets]);
    }

    /// <summary>New font loader.</summary>
    private static FontLoaderHandle NewFontLoader(FakeLoader loader, FakeLocalFonts local, DiagnosticBag bag)
    {
        Type loaderType = Type.GetType("HtmlUi.Engine.FontLoader, HtmlUi.Engine");
        Type localType = Type.GetType("HtmlUi.Engine.ILocalFonts, HtmlUi.Engine");
        Type resourceType = Type.GetType("HtmlUi.Engine.IResourceLoader, HtmlUi.Engine");
        Assert.That(loaderType, Is.Not.Null);
        Assert.That(localType, Is.Not.Null);
        Assert.That(resourceType, Is.Not.Null);
        object localProxy = LocalFontsProxy.Create(local, localType);
        object resourceProxy = ResourceLoaderProxy.Create(loader, resourceType);
        object instance = Activator.CreateInstance(loaderType, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
            null, [resourceProxy, localProxy, bag], null);
        return new FontLoaderHandle(instance);
    }

    /// <summary>New system fonts.</summary>
    private static object NewSystemFonts()
    {
        Type type = Type.GetType("HtmlUi.Engine.SystemFonts, HtmlUi.Engine");
        Assert.That(type, Is.Not.Null);
        return Activator.CreateInstance(type, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, null, null);
    }

    private static byte[] Ttf(string file) => File.ReadAllBytes(TestPaths.Font(file));

    /// <summary>Rule.</summary>
    private static FontFaceRule Rule(string family, int weight, bool italic, string basePath, params FontSource[] sources) =>
        new() { Family = family, Weight = weight, Italic = italic, Sources = sources, BasePath = basePath };

    private static Stylesheet Sheet(params FontFaceRule[] rules) => new() { FontFaces = rules };

    /// <summary>First working source wins.</summary>
    [Test]
    public void FirstWorkingSourceWins()
    {
        var loader = new FakeLoader();
        loader.Add("good.ttf", Ttf("RobotoCondensed-Regular.ttf"));
        var local = new FakeLocalFonts();
        local.Add("Local Good", Ttf("RobotoCondensed-Bold.ttf"));
        var bag = new DiagnosticBag();
        var fonts = NewFontLoader(loader, local, bag);
        var sheet = Sheet(Rule("Mine", 400, false, "base.css",
            new FontSource { Path = "good.ttf" },
            new FontSource { Local = "Local Good" }));
        FontLibrary library = fonts.Load([sheet]);
        Assert.AreEqual(1, loader.BytesReads);
        Assert.IsFalse(local.ReadFor("Local Good"));
        FontChain stack = library.Match(["Mine"], 400, false);
        Assert.That(stack, Is.Not.Null);
        Assert.AreEqual("good.ttf", stack.Primary.Name);
        Assert.AreEqual(0, bag.Items.Count);
    }

    /// <summary>Falls back to next source in order.</summary>
    [Test]
    public void FallsBackToNextSourceInOrder()
    {
        var loader = new FakeLoader();
        var local = new FakeLocalFonts();
        local.Add("Only Local", Ttf("RobotoCondensed-Bold.ttf"));
        var bag = new DiagnosticBag();
        var fonts = NewFontLoader(loader, local, bag);
        var sheet = Sheet(Rule("Mine", 700, false, "base.css",
            new FontSource { Path = "missing.ttf" },
            new FontSource { Local = "Only Local" }));
        FontLibrary library = fonts.Load([sheet]);
        FontChain stack = library.Match(["Mine"], 700, false);
        Assert.That(stack, Is.Not.Null);
        Assert.AreEqual("local:Only Local", stack.Primary.Name);
        Assert.AreEqual(1, loader.BytesReads);
        Assert.IsTrue(local.ReadFor("Only Local"));
        Assert.AreEqual(0, bag.Items.Count);
    }

    /// <summary>Damaged file falls through to next source.</summary>
    [Test]
    public void DamagedFileFallsThroughToNextSource()
    {
        var loader = new FakeLoader();
        loader.Add("damaged.ttf", [1, 2, 3, 4, 5]);
        var local = new FakeLocalFonts();
        local.Add("Local Good", Ttf("RobotoCondensed-Regular.ttf"));
        var bag = new DiagnosticBag();
        var fonts = NewFontLoader(loader, local, bag);
        var sheet = Sheet(Rule("Mine", 400, false, "base.css",
            new FontSource { Path = "damaged.ttf" },
            new FontSource { Local = "Local Good" }));
        FontLibrary library = fonts.Load([sheet]);
        FontChain stack = library.Match(["Mine"], 400, false);
        Assert.That(stack, Is.Not.Null);
        Assert.AreEqual("local:Local Good", stack.Primary.Name);
        Assert.AreEqual(0, bag.Items.Count);
    }

    /// <summary>One file is parsed once per load.</summary>
    [Test]
    public void OneFileIsParsedOncePerLoad()
    {
        var loader = new FakeLoader();
        loader.Add("shared.ttf", Ttf("RobotoCondensed-Regular.ttf"));
        var local = new FakeLocalFonts();
        var bag = new DiagnosticBag();
        var fonts = NewFontLoader(loader, local, bag);
        var sheet = Sheet(
            Rule("Alpha", 400, false, "base.css", new FontSource { Path = "shared.ttf" }),
            Rule("Beta", 700, false, "base.css", new FontSource { Path = "shared.ttf" }));
        FontLibrary library = fonts.Load([sheet]);
        Assert.AreEqual(1, loader.BytesReads);
        FontFace alpha = library.Match(["Alpha"], 400, false).Primary;
        FontFace beta = library.Match(["Beta"], 700, false).Primary;
        Assert.AreSame(alpha, beta);
    }

    /// <summary>Missing font message uses family sources and location.</summary>
    [Test]
    public void MissingFontMessageUsesFamilySourcesAndLocation()
    {
        var loader = new FakeLoader();
        var local = new FakeLocalFonts();
        local.Add("Arial", Ttf("RobotoCondensed-Regular.ttf"));
        var bag = new DiagnosticBag();
        var fonts = NewFontLoader(loader, local, bag);
        var sheet = Sheet(Rule("Nope Family", 400, false, "styles/main.css",
            new FontSource { Path = "a.ttf" },
            new FontSource { Local = "X" }));
        fonts.Load([sheet]);
        Assert.AreEqual(1, bag.Items.Count);
        Diagnostic d = bag.Items[0];
        Assert.AreEqual(DiagnosticSeverity.Warning, d.Severity);
        Assert.AreEqual("LOAD002", d.Code);
        Assert.AreEqual("font 'Nope Family' could not be loaded: a.ttf, local(X)", d.Message);
        Assert.AreEqual("check the src of @font-face; only .ttf files work", d.Hint);
        Assert.AreEqual("styles/main.css", d.Source);
        Assert.AreEqual(0, d.Line);
        Assert.AreEqual(0, d.Column);
    }

    /// <summary>Sans serif fallback uses first available family.</summary>
    [Test]
    public void SansSerifFallbackUsesFirstAvailableFamily()
    {
        var loader = new FakeLoader();
        var local = new FakeLocalFonts();
        local.Add("Helvetica", Ttf("RobotoCondensed-Regular.ttf"));
        local.Add("Helvetica Bold", Ttf("RobotoCondensed-Bold.ttf"));
        local.Add("Helvetica Italic", Ttf("RobotoCondensed-BoldItalic.ttf"));
        var bag = new DiagnosticBag();
        var fonts = NewFontLoader(loader, local, bag);
        FontLibrary library = fonts.Load([Sheet()]);
        FontChain regular = library.Match(["sans-serif"], 400, false);
        FontChain bold = library.Match(["sans-serif"], 700, false);
        FontChain italic = library.Match(["sans-serif"], 400, true);
        Assert.That(regular, Is.Not.Null);
        Assert.AreEqual("local:Helvetica", regular.Primary.Name);
        Assert.AreEqual("local:Helvetica Bold", bold.Primary.Name);
        Assert.AreEqual("local:Helvetica Italic", italic.Primary.Name);
        Assert.AreEqual(0, bag.Items.Count);
    }

    /// <summary>No font anywhere reports error.</summary>
    [Test]
    public void NoFontAnywhereReportsError()
    {
        var loader = new FakeLoader();
        var local = new FakeLocalFonts();
        var bag = new DiagnosticBag();
        var fonts = NewFontLoader(loader, local, bag);
        FontLibrary library = fonts.Load([Sheet(
            Rule("Gone", 400, false, "s.css", new FontSource { Path = "gone.ttf" }))]);
        Assert.IsNull(library.Match(["sans-serif"], 400, false));
        Assert.AreEqual(2, bag.Items.Count);
        Assert.AreEqual(DiagnosticSeverity.Warning, bag.Items[0].Severity);
        Diagnostic error = bag.Items[1];
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual("LOAD002", error.Code);
        Assert.AreEqual("no font found", error.Message);
        Assert.AreEqual("add an @font-face rule", error.Hint);
    }

    /// <summary>System fonts unknown name returns false.</summary>
    [Test]
    public void SystemFontsUnknownNameReturnsFalse()
    {
        object fonts = NewSystemFonts();
        MethodInfo tryRead = fonts.GetType().GetMethod("TryRead", BindingFlags.Public | BindingFlags.Instance);
        Assert.That(tryRead, Is.Not.Null);
        object[] args = ["Definitely Not A Real Font Family XYZ123", null];
        bool ok = (bool)tryRead.Invoke(fonts, args);
        Assert.IsFalse(ok);
        Assert.IsNull(args[1]);
    }

    /// <summary>Seeded fuzz: rules Never Throw - never throws and stays bounded.</summary>
    [Test]
    public void SeededFuzzRulesNeverThrow()
    {
        var loader = new FakeLoader();
        var local = new FakeLocalFonts();
        loader.Add("ok.ttf", Ttf("RobotoCondensed-Regular.ttf"));
        local.Add("Arial", Ttf("RobotoCondensed-Regular.ttf"));
        var rng = new SeededRandom(12345);
        var sheets = new List<Stylesheet>();
        for (int s = 0; s < 20; s++)
        {
            var rules = new List<FontFaceRule>();
            for (int r = 0; r < 25; r++)
            {
                var sources = new List<FontSource>();
                for (int k = 0; k < rng.Next(0, 4); k++)
                {
                    if (rng.Next(2) == 0)
                        sources.Add(new FontSource { Path = rng.Next(3) == 0 ? "ok.ttf" : "m" + rng.Next(1000) + ".ttf" });
                    else
                        sources.Add(new FontSource { Local = rng.Next(3) == 0 ? "Arial" : "Nope" + rng.Next(1000) });
                }
                rules.Add(new FontFaceRule
                {
                    Family = "F" + rng.Next(50),
                    Weight = rng.Next(-100, 2000),
                    Italic = rng.Next(2) == 0,
                    Sources = sources.ToArray(),
                    BasePath = "fuzz.css",
                });
            }
            sheets.Add(new Stylesheet { FontFaces = rules });
        }
        var bag = new DiagnosticBag();
        var fonts = NewFontLoader(loader, local, bag);
        FontLibrary library = fonts.Load(sheets);
        Assert.That(library, Is.Not.Null);
        FontChain stack = library.Match(["sans-serif"], 400, false);
        Assert.That(stack, Is.Not.Null);
        Assert.That(stack.Primary, Is.Not.Null);
    }

    /// <summary>Load test completes with thousands of rules.</summary>
    [Test]
    public void LoadTestCompletesWithThousandsOfRules()
    {
        var loader = new FakeLoader();
        loader.Add("shared.ttf", Ttf("RobotoCondensed-Regular.ttf"));
        var local = new FakeLocalFonts();
        const int count = 3000;
        var rules = new FontFaceRule[count];
        for (int i = 0; i < count; i++)
        {
            rules[i] = new FontFaceRule
            {
                Family = "Fam" + i,
                Weight = 400,
                Italic = false,
                Sources = [new FontSource { Path = "shared.ttf" }],
                BasePath = "load.css",
            };
        }
        var bag = new DiagnosticBag();
        var fonts = NewFontLoader(loader, local, bag);
        FontLibrary library = fonts.Load([new Stylesheet { FontFaces = rules }]);
        Assert.That(library, Is.Not.Null);
        Assert.AreEqual(1, loader.BytesReads);
        Assert.AreEqual(0, bag.Items.Count);
        FontChain stack = library.Match(["Fam2999"], 400, false);
        Assert.That(stack, Is.Not.Null);
    }
}
