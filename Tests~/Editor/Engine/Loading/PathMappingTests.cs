using System.IO;
using HtmlUi.Engine;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>Page-path mapping: inside-root rules, escapes, queries and external homes.</summary>
[TestFixture]
internal sealed class PathMappingTests
{
    /// <summary>Path Combine.</summary>
    private static string Root => Path.Combine(Path.GetTempPath(), "htmlui-path-test", "ui");

    /// <summary>Simple relative maps inside root.</summary>
    [Test]
    public void SimpleRelativeMapsInsideRoot()
    {
        Assert.IsTrue(PathMapping.TryMap(Root, "pages/home.html", out string full));
        Assert.AreEqual(Path.Combine(Root, "pages", "home.html"), full);
    }

    /// <summary>Leading slash means root.</summary>
    [Test]
    public void LeadingSlashMeansRoot()
    {
        Assert.IsTrue(PathMapping.TryMap(Root, "/pages/home.html", out string full));
        Assert.AreEqual(Path.Combine(Root, "pages", "home.html"), full);
    }

    /// <summary>Dot dot above root is refused.</summary>
    [Test]
    public void DotDotAboveRootIsRefused()
    {
        Assert.IsFalse(PathMapping.TryMap(Root, "../secret.html", out _));
        Assert.IsFalse(PathMapping.TryMap(Root, "pages/../../secret.html", out _));
    }

    /// <summary>Dot dot inside root is allowed.</summary>
    [Test]
    public void DotDotInsideRootIsAllowed()
    {
        Assert.IsTrue(PathMapping.TryMap(Root, "pages/../home.html", out string full));
        Assert.AreEqual(Path.Combine(Root, "home.html"), full);
    }

    /// <summary>Sibling prefix is not inside root.</summary>
    [Test]
    public void SiblingPrefixIsNotInsideRoot()
    {
        string sibling = Root + "2";
        Assert.IsFalse(PathMapping.TryMap(Root, "../ui2/evil.html", out _));
        Assert.IsNull(PathMapping.ToPagePath(Root, Path.Combine(sibling, "evil.html")));
    }

    /// <summary>Drive letter is refused.</summary>
    [Test]
    public void DriveLetterIsRefused()
    {
        Assert.IsFalse(PathMapping.TryMap(Root, "C:/windows/win.ini", out _));
        Assert.IsFalse(PathMapping.TryMap(Root, "C:\\windows\\win.ini", out _));
    }

    /// <summary>Query and fragment are cut before mapping.</summary>
    [Test]
    public void QueryAndFragmentAreCutBeforeMapping()
    {
        Assert.IsTrue(PathMapping.TryMap(Root, "pages/home.html?v=2#top", out string full));
        Assert.AreEqual(Path.Combine(Root, "pages", "home.html"), full);
        Assert.AreEqual("pages/home.html", PathMapping.StripQueryAndFragment("pages/home.html?v=2#top"));
        Assert.AreEqual("pages/home.html", PathMapping.StripQueryAndFragment("pages/home.html#top"));
    }

    /// <summary>Pictures of the program have their own addresses.</summary>
    [Test]
    public void PicturesOfTheProgramHaveTheirOwnAddresses()
    {
        Assert.IsTrue(RuntimeImage.TryGetName("Runtime:video", out string name));
        Assert.AreEqual("video", name);
        Assert.IsFalse(RuntimeImage.TryGetName("runtime:", out _));
        Assert.IsFalse(RuntimeImage.TryGetName("pages/home.html", out _));
        Assert.IsFalse(RuntimeImage.TryGetName(null, out _));
    }

    /// <summary>Escape after query cut is refused.</summary>
    [Test]
    public void EscapeAfterQueryCutIsRefused()
    {
        Assert.IsFalse(PathMapping.TryMap(Root, "../secret.html?x=1", out _));
    }

    /// <summary>Root itself maps to empty page path.</summary>
    [Test]
    public void RootItselfMapsToEmptyPagePath()
    {
        Assert.IsTrue(PathMapping.TryMap(Root, ".", out string full));
        Assert.AreEqual(Root, full);
        Assert.AreEqual("", PathMapping.ToPagePath(Root, Root));
    }

    /// <summary>Back slashes normalise.</summary>
    [Test]
    public void BackSlashesNormalise()
    {
        Assert.IsTrue(PathMapping.TryMap(Root, "pages\\home.html", out string full));
        Assert.AreEqual(Path.Combine(Root, "pages", "home.html"), full);
        Assert.AreEqual("pages/home.html", PathMapping.ToPagePath(Root, full));
    }

    /// <summary>Leading slash escape is refused.</summary>
    [Test]
    public void LeadingSlashEscapeIsRefused()
    {
        Assert.IsFalse(PathMapping.TryMap(Root, "/../x", out _));
        Assert.IsFalse(PathMapping.TryMap(Root, "/a/../../x", out _));
    }

    /// <summary>Percent encoded escape is refused.</summary>
    [Test]
    public void PercentEncodedEscapeIsRefused()
    {
        Assert.IsFalse(PathMapping.TryMap(Root, "..%2f..%2fx", out _));
        Assert.IsFalse(PathMapping.TryMap(Root, "a/%2e%2e/%2e%2e/x", out _));
    }

    /// <summary>Encoded and network paths are refused.</summary>
    [Test]
    public void EncodedAndNetworkPathsAreRefused()
    {
        Assert.IsFalse(PathMapping.TryMap(Root, "C:/x", out _));
        Assert.IsFalse(PathMapping.TryMap(Root, @"\\server\x", out _));
    }

    /// <summary>Internal dot dot is allowed.</summary>
    [Test]
    public void InternalDotDotIsAllowed()
    {
        Assert.IsTrue(PathMapping.TryMap(Root, "a/../b.png", out string full));
        Assert.AreEqual(Path.Combine(Root, "b.png"), full);
    }

    /// <summary>Percent decoded name maps.</summary>
    [Test]
    public void PercentDecodedNameMaps()
    {
        Assert.IsTrue(PathMapping.TryMap(Root, "my%20image.png", out string full));
        Assert.AreEqual(Path.Combine(Root, "my image.png"), full);
    }

    /// <summary>Decoded control character is refused.</summary>
    [Test]
    public void DecodedControlCharacterIsRefused()
    {
        Assert.IsFalse(PathMapping.TryMap(Root, "a%00b.png", out _));
    }

    /// <summary>Lone percent is handled.</summary>
    [Test]
    public void LonePercentIsHandled()
    {
        Assert.IsTrue(PathMapping.TryMap(Root, "%", out string full));
        Assert.AreEqual(Path.Combine(Root, "%"), full);
    }

    /// <summary>Invalid percent escape is handled.</summary>
    [Test]
    public void InvalidPercentEscapeIsHandled()
    {
        Assert.IsTrue(PathMapping.TryMap(Root, "%zz", out string full));
        Assert.AreEqual(Path.Combine(Root, "%zz"), full);
    }

    /// <summary>Emoji file name with space maps.</summary>
    [Test]
    public void EmojiFileNameWithSpaceMaps()
    {
        string path = "\U0001F600%20face.png";
        Assert.IsTrue(PathMapping.TryMap(Root, path, out string full));
        Assert.AreEqual(Path.Combine(Root, "\U0001F600 face.png"), full);
        Assert.AreEqual("\U0001F600 face.png", PathMapping.ToPagePath(Root, full));
    }
}
