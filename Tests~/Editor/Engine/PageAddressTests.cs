using System;
using System.Text;
using NUnit.Framework;
using HtmlUi.Engine;

namespace HtmlUi.Tests.Engine;

/// <summary>Page address resolution: schemed references stay, relative ones go to the loader.</summary>
[TestFixture]
internal class PageAddressTests
{
    /// <summary>Fake loader: joins base and reference with a slash and records the last call.</summary>
    private sealed class FakeLoader : IResourceLoader
    {
        public string LastBase;
        public string LastRelative;
        public int Calls;

        public bool TryReadText(string path, out string text) { text = null; return false; }
        public bool TryReadBytes(string path, out byte[] bytes) { bytes = null; return false; }

        /// <summary>Resolve.</summary>
        public string Resolve(string basePath, string relative)
        {
            Calls++;
            LastBase = basePath;
            LastRelative = relative;
            return basePath + "/" + relative;
        }
    }

    /// <summary>Relative goes to loader.</summary>
    [Test]
    public void RelativeGoesToLoader()
    {
        var loader = new FakeLoader();
        var result = PageAddress.Resolve(loader, "pages/home", "img/a.png");
        Assert.AreEqual("pages/home/img/a.png", result);
        Assert.AreEqual(1, loader.Calls);
        Assert.AreEqual("pages/home", loader.LastBase);
        Assert.AreEqual("img/a.png", loader.LastRelative);
    }

    /// <summary>Https stays as is.</summary>
    [Test]
    public void HttpsStaysAsIs()
    {
        var loader = new FakeLoader();
        var result = PageAddress.Resolve(loader, "pages/home", "https://example.com/a.png");
        Assert.AreEqual("https://example.com/a.png", result);
        Assert.AreEqual(0, loader.Calls);
    }

    /// <summary>Data stays as is.</summary>
    [Test]
    public void DataStaysAsIs()
    {
        var loader = new FakeLoader();
        var result = PageAddress.Resolve(loader, "pages/home", "data:image/png;base64,AAAA");
        Assert.AreEqual("data:image/png;base64,AAAA", result);
        Assert.AreEqual(0, loader.Calls);
    }

    /// <summary>Runtime scheme stays as is.</summary>
    [Test]
    public void RuntimeSchemeStaysAsIs()
    {
        var loader = new FakeLoader();
        var result = PageAddress.Resolve(loader, "pages/home", "runtime:foo/bar.png");
        Assert.AreEqual("runtime:foo/bar.png", result);
        Assert.AreEqual(0, loader.Calls);
    }

    /// <summary>Windows path like text stays as is.</summary>
    [Test]
    public void WindowsPathLikeTextStaysAsIs()
    {
        // "C:/x.png" parses as an absolute URI (file scheme), so it stays as it comes out.
        var loader = new FakeLoader();
        var result = PageAddress.Resolve(loader, "pages/home", "C:/x.png");
        Assert.AreEqual("C:/x.png", result);
        Assert.AreEqual(0, loader.Calls);
    }

    /// <summary>Rooted path goes to loader.</summary>
    [Test]
    public void RootedPathGoesToLoader()
    {
        // "/x.png" is not an absolute URI, so it goes to the loader unchanged.
        var loader = new FakeLoader();
        var result = PageAddress.Resolve(loader, "pages/home", "/x.png");
        Assert.AreEqual("pages/home//x.png", result);
        Assert.AreEqual(1, loader.Calls);
        Assert.AreEqual("/x.png", loader.LastRelative);
    }

    /// <summary>Empty reference stays empty instead of resolving to the base document.</summary>
    [Test]
    public void EmptyStaysEmpty()
    {
        var loader = new FakeLoader();
        Assert.AreEqual("", PageAddress.Resolve(loader, "pages/home.html", ""));
        Assert.AreEqual(0, loader.Calls);
    }

    /// <summary>Seeded fuzz: never Throws - never throws and stays bounded.</summary>
    [Test]
    public void SeededFuzzNeverThrows()
    {
        var rng = new SeededRandom(24680);
        string[] fragments = { "a", "/", ":", ".", "https", "data", "runtime", "C", "?", "#", " ", "" };
        var loader = new FakeLoader();
        for (int i = 0; i < 2000; i++)
        {
            var sb = new StringBuilder();
            int count = rng.Next(0, 10);
            for (int j = 0; j < count; j++) sb.Append(fragments[rng.Next(fragments.Length)]);
            Assert.IsNotNull(PageAddress.Resolve(loader, "base", sb.ToString()));
        }
    }

    /// <summary>Many references complete.</summary>
    [Test]
    public void ManyReferencesComplete()
    {
        var loader = new FakeLoader();
        for (int i = 0; i < 5000; i++)
            Assert.AreEqual("b/" + i + ".png", PageAddress.Resolve(loader, "b", i + ".png"));
        Assert.AreEqual(5000, loader.Calls);
    }
}
