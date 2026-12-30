using System;
using NUnit.Framework;
using HtmlUi.Dom;
using HtmlUi.Engine;

namespace HtmlUi.Tests.Engine;

/// <summary>Viewport meta parsing: defaults, bad numbers ignored, fit scale from design size.</summary>
[TestFixture]
internal class ViewportScaleTests
{
    /// <summary>Page.</summary>
    private static Document Page(string html)
    {
        return HtmlParser.Parse(html, "test.html", new DiagnosticBag());
    }

    /// <summary>With meta.</summary>
    private static Document WithMeta(string content)
    {
        return Page("<html><head><meta name=\"viewport\" content=\"" + content + "\"></head><body></body></html>");
    }

    /// <summary>No meta uses default size.</summary>
    [Test]
    public void NoMetaUsesDefaultSize()
    {
        var scale = ViewportScale.Of(Page("<html><body></body></html>"));
        Assert.AreEqual(1920f, scale.DesignWidth);
        Assert.AreEqual(1080f, scale.DesignHeight);
    }

    /// <summary>Width and height are read.</summary>
    [Test]
    public void WidthAndHeightAreRead()
    {
        var scale = ViewportScale.Of(WithMeta("width=800, height=600"));
        Assert.AreEqual(800f, scale.DesignWidth);
        Assert.AreEqual(600f, scale.DesignHeight);
    }

    /// <summary>Width and height are not swapped.</summary>
    [Test]
    public void WidthAndHeightAreNotSwapped()
    {
        // Asymmetric values: width must stay width and height must stay height.
        var scale = ViewportScale.Of(WithMeta("width=1200, height=300"));
        Assert.AreEqual(1200f, scale.DesignWidth);
        Assert.AreEqual(300f, scale.DesignHeight);
    }

    /// <summary>Only width keeps default height.</summary>
    [Test]
    public void OnlyWidthKeepsDefaultHeight()
    {
        var scale = ViewportScale.Of(WithMeta("width=800"));
        Assert.AreEqual(800f, scale.DesignWidth);
        Assert.AreEqual(1080f, scale.DesignHeight);
    }

    /// <summary>Spaces around parts are ignored.</summary>
    [Test]
    public void SpacesAroundPartsAreIgnored()
    {
        var scale = ViewportScale.Of(WithMeta("  width = 640 , height = 480 "));
        Assert.AreEqual(640f, scale.DesignWidth);
        Assert.AreEqual(480f, scale.DesignHeight);
    }

    /// <summary>Device width keyword is ignored.</summary>
    [Test]
    public void DeviceWidthKeywordIsIgnored()
    {
        var scale = ViewportScale.Of(WithMeta("width=device-width, height=device-height"));
        Assert.AreEqual(1920f, scale.DesignWidth);
        Assert.AreEqual(1080f, scale.DesignHeight);
    }

    /// <summary>Zero is ignored.</summary>
    [Test]
    public void ZeroIsIgnored()
    {
        var scale = ViewportScale.Of(WithMeta("width=0, height=0"));
        Assert.AreEqual(1920f, scale.DesignWidth);
        Assert.AreEqual(1080f, scale.DesignHeight);
    }

    /// <summary>Negative is ignored.</summary>
    [Test]
    public void NegativeIsIgnored()
    {
        var scale = ViewportScale.Of(WithMeta("width=-800, height=-600"));
        Assert.AreEqual(1920f, scale.DesignWidth);
        Assert.AreEqual(1080f, scale.DesignHeight);
    }

    /// <summary>Na n is ignored.</summary>
    [Test]
    public void NaNIsIgnored()
    {
        var scale = ViewportScale.Of(WithMeta("width=NaN, height=480"));
        Assert.AreEqual(1920f, scale.DesignWidth);
        Assert.AreEqual(480f, scale.DesignHeight);
    }

    /// <summary>Text is ignored.</summary>
    [Test]
    public void TextIsIgnored()
    {
        var scale = ViewportScale.Of(WithMeta("width=abc, height=xyz"));
        Assert.AreEqual(1920f, scale.DesignWidth);
        Assert.AreEqual(1080f, scale.DesignHeight);
    }

    /// <summary>Infinity and huge values are ignored.</summary>
    [Test]
    public void InfinityAndHugeValuesAreIgnored()
    {
        var scale = ViewportScale.Of(WithMeta("width=Infinity, height=1e9"));
        Assert.AreEqual(1920f, scale.DesignWidth);
        Assert.AreEqual(1080f, scale.DesignHeight);
    }

    /// <summary>Last meta wins.</summary>
    [Test]
    public void LastMetaWins()
    {
        var doc = Page("<html><head><meta name=\"viewport\" content=\"width=800, height=600\"><meta name=\"viewport\" content=\"width=400, height=300\"></head><body></body></html>");
        var scale = ViewportScale.Of(doc);
        Assert.AreEqual(400f, scale.DesignWidth);
        Assert.AreEqual(300f, scale.DesignHeight);
    }

    /// <summary>For exact double is two.</summary>
    [Test]
    public void ForExactDoubleIsTwo()
    {
        // 1920x1080 on 3840x2160: both ratios are 2.
        var scale = ViewportScale.Of(Page("<html><body></body></html>"));
        Assert.AreEqual(2f, scale.For(3840, 2160), 0.0001f);
    }

    /// <summary>For smaller width bound.</summary>
    [Test]
    public void ForSmallerWidthBound()
    {
        // 1920x1080 on 1280x1024: width ratio 1280/1920 = 0.6667 is the smaller one.
        var scale = ViewportScale.Of(Page("<html><body></body></html>"));
        Assert.AreEqual(0.6667f, scale.For(1280, 1024), 0.0001f);
    }

    /// <summary>For portrait uses height bound not width.</summary>
    [Test]
    public void ForPortraitUsesHeightBoundNotWidth()
    {
        // 1920x1080 on 1080x1920: width ratio 1080/1920 = 0.5625, height ratio 1920/1080 = 1.7778.
        // The smaller (width) ratio must win; taking the height ratio would give 1.7778.
        var scale = ViewportScale.Of(Page("<html><body></body></html>"));
        Assert.AreEqual(0.5625f, scale.For(1080, 1920), 0.0001f);
    }

    /// <summary>For asymmetric design uses smaller axis.</summary>
    [Test]
    public void ForAsymmetricDesignUsesSmallerAxis()
    {
        // Design 1000x500 on screen 2000x1500: width ratio 2, height ratio 3; smaller is width.
        var scale = ViewportScale.Of(WithMeta("width=1000, height=500"));
        Assert.AreEqual(2f, scale.For(2000, 1500), 0.0001f);
        // Design 1000x500 on screen 3000x1000: width ratio 3, height ratio 2; smaller is height.
        Assert.AreEqual(2f, scale.For(3000, 1000), 0.0001f);
    }

    /// <summary>Seeded fuzz: never Throws - never throws and stays bounded.</summary>
    [Test]
    public void SeededFuzzNeverThrows()
    {
        var rng = new SeededRandom(6789);
        string[] parts = { "width", "height", "device-width", "0", "-1", "NaN", "Infinity", "1e9", "800", "abc", "=", ",", " " };
        for (int i = 0; i < 2000; i++)
        {
            var content = "";
            int count = rng.Next(1, 12);
            for (int j = 0; j < count; j++) content += parts[rng.Next(parts.Length)];
            var scale = ViewportScale.Of(WithMeta(content));
            Assert.IsTrue(scale.DesignWidth >= 1f && scale.DesignWidth < 100000f);
            Assert.IsTrue(scale.DesignHeight >= 1f && scale.DesignHeight < 100000f);
            Assert.IsFalse(float.IsNaN(scale.DesignWidth));
            Assert.IsFalse(float.IsNaN(scale.DesignHeight));
        }
    }

    /// <summary>Many metas complete.</summary>
    [Test]
    public void ManyMetasComplete()
    {
        var html = "<html><head>";
        for (int i = 0; i < 5000; i++) html += "<meta name=\"viewport\" content=\"width=" + (100 + i) + ", height=200\">";
        html += "</head><body></body></html>";
        var scale = ViewportScale.Of(Page(html));
        Assert.AreEqual(5099f, scale.DesignWidth);
        Assert.AreEqual(200f, scale.DesignHeight);
    }

    [Test] public void NamesAreReadWithoutRegardToCase()
        => Assert.AreEqual(new ViewportScale(800f, 400f), ViewportScale.Of(HtmlParser.Parse("<html><head><meta name=Viewport content='Width=800, HEIGHT=400'></head><body></body></html>", "t.html", new DiagnosticBag())));
}
