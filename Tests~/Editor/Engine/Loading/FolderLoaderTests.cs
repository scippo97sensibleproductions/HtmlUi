using System.Collections.Generic;
using System.IO;
using HtmlUi.Engine;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>Reading files below one folder.</summary>
internal sealed class FolderLoaderTests
{
    private string folder;

    [SetUp] public void SetUp()
    {
        folder = Path.Combine(Path.GetTempPath(), "htmlui-" + Path.GetRandomFileName());
        Directory.CreateDirectory(Path.Combine(folder, "ui", "menu"));
        File.WriteAllText(Path.Combine(folder, "ui", "menu", "a page.html"), "pâge");
        File.WriteAllText(Path.Combine(folder, "secret.txt"), "secret");
    }

    [TearDown] public void TearDown() => Directory.Delete(folder, recursive: true);

    [Test] public void ReadsOnlyInsideTheFolder()
    {
        var loader = new FolderLoader(Path.Combine(folder, "ui"));
        Assert.IsTrue(loader.TryReadText("menu/a%20page.html?v=2#top", out string text));
        Assert.AreEqual("pâge", text);
        Assert.IsTrue(loader.TryReadBytes("/menu/a page.html", out byte[] bytes));
        Assert.AreEqual(5, bytes.Length);
        foreach (string path in new[] { "../secret.txt", "%2e%2e/secret.txt", "menu/../../secret.txt", Path.Combine(folder, "secret.txt"), "", "menu", "none.html", "http://a.b/c.html" })
            Assert.IsFalse(loader.TryReadText(path, out _), path);
    }

    /// <summary>References start at their file.</summary>
    [TestCase("menu/a.html", "b.css", "menu/b.css")]
    [TestCase("menu/a.html", "../b.css?v=1", "b.css")]
    [TestCase("menu/a.html", "/b.css", "b.css")]
    [TestCase("menu/a.html", "../../b.css", null)]
    [TestCase("menu/a.html", "#top", "menu/a.html")]
    public void ReferencesStartAtTheirFile(string file, string reference, string expected)
        => Assert.AreEqual(expected, new FolderLoader(folder).Resolve(file, reference));

    [Test] public void ALockedFileIsExplained()
    {
        var warnings = new List<string>();
        var loader = new FolderLoader(folder, warnings.Add);
        using var locked = new FileStream(Path.Combine(folder, "secret.txt"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        Assert.IsFalse(loader.TryReadText("secret.txt", out _));
        Assert.AreEqual(1, warnings.Count);
        StringAssert.Contains("secret.txt", warnings[0]);
    }
}
