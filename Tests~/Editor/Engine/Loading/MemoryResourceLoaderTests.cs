using System;
using System.Collections.Generic;
using System.Text;
using HtmlUi.Engine;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>The in-memory loader: same path rules as files, text without a byte order mark.</summary>
internal sealed class MemoryResourceLoaderTests
{
    /// <summary>Text and bytes round-trip, with a leading slash or not.</summary>
    [Test]
    public void ReadsWhatWasAdded()
    {
        var loader = new MemoryResourceLoader()
            .Add("menu/a.html", "pâge")
            .Add("/menu/b.png", new byte[] { 1, 2, 3 });
        Assert.IsTrue(loader.TryReadText("menu/a.html", out string text));
        Assert.AreEqual("pâge", text);
        Assert.IsTrue(loader.TryReadText("/menu/a.html?v=2#top", out _));
        Assert.IsTrue(loader.TryReadBytes("menu/b.png", out byte[] bytes));
        Assert.AreEqual(new byte[] { 1, 2, 3 }, bytes);
        Assert.IsFalse(loader.TryReadText("menu/missing.html", out _));
    }

    /// <summary>A byte order mark is not part of the text, like reading a UTF-8 file.</summary>
    [Test]
    public void ByteOrderMarkIsStripped()
    {
        var bytes = new List<byte> { 0xEF, 0xBB, 0xBF };
        bytes.AddRange(Encoding.UTF8.GetBytes("héllo"));
        var loader = new MemoryResourceLoader().Add("a.html", bytes.ToArray());
        Assert.IsTrue(loader.TryReadText("a.html", out string text));
        Assert.AreEqual("héllo", text);
    }

    /// <summary>Paths leaving the folder are refused on read, on resolve, and on add.</summary>
    [Test]
    public void EscapesAreRefused()
    {
        var loader = new MemoryResourceLoader().Add("menu/a.html", "x");
        Assert.IsFalse(loader.TryReadText("../secret.txt", out _));
        Assert.IsFalse(loader.TryReadText("menu/../../secret.txt", out _));
        Assert.IsFalse(loader.TryReadText("http://a.b/c.html", out _));
        Assert.IsNull(loader.Resolve("menu/a.html", "../../b.css"));
        Assert.Throws<ArgumentException>(() => loader.Add("../evil.html", "x"));
        Assert.Throws<ArgumentException>(() => loader.Add("", "x"));
    }

    /// <summary>References resolve like the folder loader, dot segments folded.</summary>
    [TestCase("menu/a.html", "b.css", "menu/b.css")]
    [TestCase("menu/a.html", "../b.css?v=1", "b.css")]
    [TestCase("menu/a.html", "/b.css", "b.css")]
    [TestCase("menu/a.html", "#top", "menu/a.html")]
    [TestCase("menu/a.html", "./sub/../b.css", "menu/b.css")]
    public void ReferencesStartAtTheirFile(string file, string reference, string expected)
        => Assert.AreEqual(expected, new MemoryResourceLoader().Resolve(file, reference));

    /// <summary>Stored bytes cannot be mutated through a read result or the caller's array.</summary>
    [Test]
    public void StoredBytesAreCopies()
    {
        byte[] source = { 1, 2 };
        var loader = new MemoryResourceLoader().Add("a.png", source);
        source[0] = 9;
        Assert.IsTrue(loader.TryReadBytes("a.png", out byte[] bytes));
        Assert.AreEqual((byte)1, bytes[0]);
        bytes[0] = 7;
        Assert.IsTrue(loader.TryReadBytes("a.png", out byte[] again));
        Assert.AreEqual((byte)1, again[0]);
    }

    /// <summary>The dictionary constructor copies and normalizes its keys.</summary>
    [Test]
    public void DictionaryConstructorCopies()
    {
        var files = new Dictionary<string, byte[]> { ["./menu//a.html"] = Encoding.UTF8.GetBytes("x") };
        var loader = new MemoryResourceLoader(files);
        Assert.IsTrue(loader.TryReadText("menu/a.html", out string text));
        Assert.AreEqual("x", text);
    }
}
