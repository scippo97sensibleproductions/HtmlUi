using System;
using NUnit.Framework;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Layout;
using HtmlUi.Paint;

namespace HtmlUi.Tests.Paint.Display;

/// <summary>Hand-built boxes with hand-computed thumb geometry for <c>Scrollbar</c> and <c>ScrollbarPainter</c>.</summary>
[TestFixture]
internal sealed class ScrollbarTests
{
    private static LayoutBox Box(float w, float h, float scrollW, float scrollH, float scrollX = 0f, float scrollY = 0f,
        Overflow overflowX = Overflow.Auto, Overflow overflowY = Overflow.Auto, Edges<float> border = default)
    {
        return new LayoutBox
        {
            Style = new ComputedStyle { OverflowX = overflowX, OverflowY = overflowY },
            Width = w, Height = h, Border = border,
            ScrollWidth = scrollW, ScrollHeight = scrollH, ScrollX = scrollX, ScrollY = scrollY,
        };
    }

    /// <summary>Vertical thumb at scroll zero.</summary>
    [Test]
    public void VerticalThumbAtScrollZero()
    {
        // Padding 100x100. Content 100x400: thumbLen = 100*100/400 = 25 (>= 24 min). At scroll 0.
        var box = Box(100f, 100f, 100f, 400f);
        Assert.IsTrue(Scrollbar.TryGet(box, vertical: true, out var bar));
        Assert.AreEqual(new PageRect(94f, 0f, 6f, 25f), bar.Thumb);
        Assert.AreEqual(0f, bar.TrackStart);
        Assert.AreEqual(75f, bar.Travel);
        Assert.AreEqual(300f, bar.MaxScroll);
    }

    /// <summary>Horizontal thumb at scroll zero.</summary>
    [Test]
    public void HorizontalThumbAtScrollZero()
    {
        // Swapped: content 400x100, thumbLen 25 along X, at far edge vertically.
        var box = Box(100f, 100f, 400f, 100f);
        Assert.IsTrue(Scrollbar.TryGet(box, vertical: false, out var bar));
        Assert.AreEqual(new PageRect(0f, 94f, 25f, 6f), bar.Thumb);
        Assert.AreEqual(0f, bar.TrackStart);
        Assert.AreEqual(75f, bar.Travel);
        Assert.AreEqual(300f, bar.MaxScroll);
    }

    /// <summary>Vertical and horizontal use different numbers.</summary>
    [Test]
    public void VerticalAndHorizontalUseDifferentNumbers()
    {
        // Padding 200x100. X: content 800 => thumb 200*200/800=50, travel 150, max 600.
        // Y: content 400 => thumb 100*100/400=25, travel 75, max 300.
        var box = Box(200f, 100f, 800f, 400f);
        Assert.IsTrue(Scrollbar.TryGet(box, vertical: false, out var hx));
        Assert.AreEqual(new PageRect(0f, 94f, 50f, 6f), hx.Thumb);
        Assert.AreEqual(150f, hx.Travel);
        Assert.AreEqual(600f, hx.MaxScroll);
        Assert.IsTrue(Scrollbar.TryGet(box, vertical: true, out var vy));
        Assert.AreEqual(new PageRect(194f, 0f, 6f, 25f), vy.Thumb);
        Assert.AreEqual(75f, vy.Travel);
        Assert.AreEqual(300f, vy.MaxScroll);
    }

    /// <summary>Thumb moves to mid and end with different rates.</summary>
    [Test]
    public void ThumbMovesToMidAndEndWithDifferentRates()
    {
        // X max 600 travel 150 => 4 scroll/px of thumb. Y max 300 travel 75 => also 4, but
        // 150 scroll is mid on X (1/4 of range) and half on Y: offsets differ.
        var box = Box(200f, 100f, 800f, 400f, scrollX: 150f, scrollY: 150f);
        Assert.IsTrue(Scrollbar.TryGet(box, vertical: false, out var hx));
        Assert.AreEqual(37.5f, hx.Thumb.X);
        Assert.IsTrue(Scrollbar.TryGet(box, vertical: true, out var vy));
        Assert.AreEqual(37.5f, vy.Thumb.Y);
        Assert.AreEqual(150f, hx.ScrollAt(hx.Thumb.X));
        Assert.AreEqual(150f, vy.ScrollAt(vy.Thumb.Y));
    }

    /// <summary>Vertical thumb at max reaches padding bottom.</summary>
    [Test]
    public void VerticalThumbAtMaxReachesPaddingBottom()
    {
        var box = Box(100f, 100f, 100f, 400f, scrollY: 300f);
        Assert.IsTrue(Scrollbar.TryGet(box, vertical: true, out var bar));
        Assert.AreEqual(100f, bar.Thumb.Bottom);
        Assert.AreEqual(300f, bar.MaxScroll);
    }

    /// <summary>Horizontal thumb at max reaches padding right.</summary>
    [Test]
    public void HorizontalThumbAtMaxReachesPaddingRight()
    {
        var box = Box(100f, 100f, 400f, 100f, scrollX: 300f);
        Assert.IsTrue(Scrollbar.TryGet(box, vertical: false, out var bar));
        Assert.AreEqual(100f, bar.Thumb.Right);
    }

    /// <summary>Minimum thumb length applies on huge content.</summary>
    [Test]
    public void MinimumThumbLengthAppliesOnHugeContent()
    {
        // 100*100/1000000 = 0.01, far below 24, so the minimum applies. Travel 76, max 999900.
        var box = Box(100f, 100f, 100f, 1000000f);
        Assert.IsTrue(Scrollbar.TryGet(box, vertical: true, out var bar));
        Assert.AreEqual(24f, bar.Thumb.Height);
        Assert.AreEqual(76f, bar.Travel);
        Assert.AreEqual(999900f, bar.MaxScroll);
    }

    /// <summary>Minimum length not applied when proportional is larger.</summary>
    [Test]
    public void MinimumLengthNotAppliedWhenProportionalIsLarger()
    {
        // 100*100/200 = 50 > 24 => 50. Travel 50, max 100.
        var box = Box(100f, 100f, 100f, 200f);
        Assert.IsTrue(Scrollbar.TryGet(box, vertical: true, out var bar));
        Assert.AreEqual(50f, bar.Thumb.Height);
        Assert.AreEqual(50f, bar.Travel);
        Assert.AreEqual(100f, bar.MaxScroll);
    }

    /// <summary>Thumb capped at track when padding smaller than minimum.</summary>
    [Test]
    public void ThumbCappedAtTrackWhenPaddingSmallerThanMinimum()
    {
        // Padding height 10 < 24: thumbLen = min(max(10*10/100,24),10) = 10, travel 0.
        var box = Box(100f, 10f, 100f, 100f);
        Assert.IsTrue(Scrollbar.TryGet(box, vertical: true, out var bar));
        Assert.AreEqual(10f, bar.Thumb.Height);
        Assert.AreEqual(0f, bar.Travel);
        Assert.AreEqual(90f, bar.MaxScroll);
        Assert.AreEqual(0f, bar.ScrollAt(5f));
    }

    /// <summary>Borders shift thumb and track.</summary>
    [Test]
    public void BordersShiftThumbAndTrack()
    {
        // Width 120 border L15 R5 => padding 100 at x15. Height 140 T30 B10 => padding 100 at y30.
        // Vertical thumb at x = 15+100-6 = 109, trackStart 30, len 25 (content 400).
        // Horizontal thumb at y = 30+100-6 = 124, trackStart 15, len 25 (content 400).
        var border = new Edges<float>(30f, 5f, 10f, 15f);
        var box = Box(120f, 140f, 400f, 400f, border: border);
        Assert.IsTrue(Scrollbar.TryGet(box, vertical: true, out var vertical));
        Assert.AreEqual(new PageRect(109f, 30f, 6f, 25f), vertical.Thumb);
        Assert.AreEqual(150f, vertical.ScrollAt(67.5f));
        Assert.IsTrue(Scrollbar.TryGet(box, vertical: false, out var horizontal));
        Assert.AreEqual(new PageRect(15f, 124f, 25f, 6f), horizontal.Thumb);
    }

    /// <summary>No thumb when the axis does not scroll.</summary>
    [TestCase(Overflow.Visible, 400f)]
    [TestCase(Overflow.Hidden, 400f)]
    [TestCase(Overflow.Auto, 100f)]
    public void NoThumbWhenTheAxisDoesNotScroll(Overflow overflow, float content)
        => Assert.IsFalse(Scrollbar.TryGet(Box(100f, 100f, 100f, content, overflowY: overflow), vertical: true, out _));
}
