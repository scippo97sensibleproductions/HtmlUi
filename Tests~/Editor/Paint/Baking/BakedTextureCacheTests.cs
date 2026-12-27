using System;
using System.Collections.Generic;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Paint;
using NUnit.Framework;

namespace HtmlUi.Tests.Paint.Baking;

/// <summary>Cache identity, value keying and Trim retention.</summary>
[TestFixture]
public sealed class BakedTextureCacheTests
{
    /// <summary>Img.</summary>
    private static GradientImage Img(float angle = 90, int c1 = 0x000000, int c2 = 0xFFFFFF) =>
        new LinearGradient
        {
            AngleDeg = angle,
            Stops =
            [
                new GradientStop(Color4.FromHex(c1), Length.FromPercent(0)),
                new GradientStop(Color4.FromHex(c2), Length.FromPercent(100)),
            ],
        };

    /// <summary>Req.</summary>
    private static BakeRequest Req(GradientImage img, GradientImage mask = null, float w = 10, float h = 10, float scale = 1f, bool repeat = false) =>
        new(img, mask, w, h, scale, repeat);

    /// <summary>Cache hit same id.</summary>
    [Test]
    public void CacheHit_SameId()
    {
        var c = new BakedTextureCache();
        int a = c.GetOrBake(Req(Img()));
        int b = c.GetOrBake(Req(Img()));
        Assert.That(b, Is.EqualTo(a));
        Assert.That(c.Get(a), Is.Not.Null);
    }

    /// <summary>Different inputs different ids.</summary>
    [Test]
    public void DifferentInputs_DifferentIds()
    {
        var c = new BakedTextureCache();
        int a = c.GetOrBake(Req(Img()));
        int b = c.GetOrBake(Req(Img(45)));
        int d = c.GetOrBake(Req(Img(), w: 20));
        int e = c.GetOrBake(Req(Img(90, 0xFF0000)));
        Assert.That(new[] { a, b, d, e }.Distinct().Count(), Is.EqualTo(4));
    }

    /// <summary>Corner keyed.</summary>
    [Test]
    public void Corner_Keyed()
    {
        var c = new BakedTextureCache();
        var named = new LinearGradient { Corner = GradientCorner.TopRight, Stops = Img().Stops };
        int a = c.GetOrBake(Req(Img()));
        int b = c.GetOrBake(Req(named));
        Assert.That(a, Is.Not.EqualTo(b));
    }

    /// <summary>Ids never reused.</summary>
    [Test]
    public void IdsNeverReused()
    {
        var c = new BakedTextureCache(maxIdleBytes: 0);
        int a = c.GetOrBake(Req(Img()));
        c.Trim(); c.Trim();
        Assert.That(c.Get(a), Is.Null);
        int b = c.GetOrBake(Req(Img()));
        Assert.That(b, Is.Not.EqualTo(a));
        Assert.That(b, Is.GreaterThan(a));
    }

    /// <summary>Trim keeps recently requested.</summary>
    [Test]
    public void Trim_KeepsRecentlyRequested()
    {
        var c = new BakedTextureCache(maxIdleBytes: 0);
        int a = c.GetOrBake(Req(Img()));
        int b = c.GetOrBake(Req(Img(45)));
        c.Trim();
        Assert.That(c.Get(a), Is.Not.Null);
        Assert.That(c.Get(b), Is.Not.Null);
        int a2 = c.GetOrBake(Req(Img()));
        Assert.That(a2, Is.EqualTo(a));
        c.Trim();
        Assert.That(c.Get(a), Is.Not.Null);
        Assert.That(c.Get(b), Is.Null);
        c.Trim();
        Assert.That(c.Get(a), Is.Null);
    }

    /// <summary>Trim twice drops unrequested.</summary>
    [Test]
    public void Trim_Twice_DropsUnrequested()
    {
        var c = new BakedTextureCache(maxIdleBytes: 0);
        int a = c.GetOrBake(Req(Img()));
        c.Trim();
        Assert.That(c.Get(a), Is.Not.Null);
        c.Trim();
        Assert.That(c.Get(a), Is.Null);
    }

    /// <summary>The focus goes back and forth between controls; their patterns must not be baked again each time.</summary>
    [Test]
    public void WhatWasShownAMomentAgoIsNotBakedAgain()
    {
        var c = new BakedTextureCache();
        int a = c.GetOrBake(Req(Img(45)));
        for (int i = 0; i < 10; i++) c.Trim();
        Assert.That(c.GetOrBake(Req(Img(45))), Is.EqualTo(a));
    }

    /// <summary>An animated gradient asks for another texture every frame, which must not fill the memory.</summary>
    [Test]
    public void AnAnimatedGradientKeepsALimitedNumber()
    {
        var c = new BakedTextureCache();
        var ids = new List<int>();
        for (int i = 0; i < 300; i++)
        {
            ids.Add(c.GetOrBake(Req(Img(i))));
            c.Trim();
        }
        Assert.That(ids.Count(id => c.Get(id) != null), Is.InRange(2, 70));
        Assert.That(c.Get(ids[^1]), Is.Not.Null, "the newest stays");
        Assert.That(c.Get(ids[0]), Is.Null, "the oldest goes first");
    }

    /// <summary>Get unknown id returns null.</summary>
    [Test]
    public void GetUnknownId_ReturnsNull()
    {
        var c = new BakedTextureCache();
        Assert.That(c.Get(9999), Is.Null);
        Assert.That(c.Get(0), Is.Null);
    }

    /// <summary>Repeat flag stored and keyed.</summary>
    [Test]
    public void RepeatFlag_StoredAndKeyed()
    {
        var c = new BakedTextureCache();
        int a = c.GetOrBake(Req(Img(), repeat: true));
        int b = c.GetOrBake(Req(Img()));
        Assert.That(a, Is.Not.EqualTo(b));
        Assert.That(c.Get(a).Repeat, Is.True);
        Assert.That(c.Get(b).Repeat, Is.False);
    }

    /// <summary>Scale keyed size unchanged.</summary>
    [Test]
    public void Scale_Keyed_SizeUnchanged()
    {
        var c = new BakedTextureCache();
        int a = c.GetOrBake(Req(Img()));
        int b = c.GetOrBake(Req(Img(), scale: 2f));
        Assert.That(a, Is.Not.EqualTo(b));
        Assert.That(c.Get(a).Width, Is.EqualTo(10));
        Assert.That(c.Get(b).Width, Is.EqualTo(10));
    }

    /// <summary>Mask keyed.</summary>
    [Test]
    public void Mask_Keyed()
    {
        var c = new BakedTextureCache();
        var mask = Img(90, 0x000000, 0x000000);
        int a = c.GetOrBake(Req(Img()));
        int b = c.GetOrBake(new BakeRequest(Img(), mask, 10, 10, 1f, false));
        Assert.That(a, Is.Not.EqualTo(b));
    }

    /// <summary>Null image does not throw.</summary>
    [Test]
    public void NullImage_DoesNotThrow()
    {
        var c = new BakedTextureCache();
        int id = c.GetOrBake(new BakeRequest(null, null, 10, 10, 1f, false));
        Assert.That(c.Get(id), Is.Not.Null);
        Assert.That(c.Get(id).Rgba.Length, Is.GreaterThan(0));
    }

    /// <summary>Texture fields set.</summary>
    [Test]
    public void TextureFields_Set()
    {
        var c = new BakedTextureCache();
        int id = c.GetOrBake(Req(Img(), w: 13, h: 7));
        var t = c.Get(id);
        Assert.That(t.Id, Is.EqualTo(id));
        Assert.That(t.Width, Is.EqualTo(13));
        Assert.That(t.Height, Is.EqualTo(1));
        Assert.That(t.Rgba.Length, Is.EqualTo(13 * 1 * 4));
    }
}
