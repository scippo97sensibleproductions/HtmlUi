using System;
using HtmlUi.Css;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Properties;

/// <summary>Background, mask, shadow and image fitting values.</summary>
internal sealed class BackgroundPropertiesTests
{
    /// <summary>Background color parses.</summary>
    [TestCase("red", 1f, 0f, 0f, 1f)]
    [TestCase("transparent", 0f, 0f, 0f, 0f)]
    [TestCase("rgb(0, 128, 255)", 0f, 128f / 255f, 1f, 1f)]
    public void BackgroundColorParses(string value, float r, float g, float b, float a)
    {
        var style = PropertyCases.Apply("background-color", value);
        Assert.AreEqual(new Color4(r, g, b, a), style.BackgroundColor);
    }

    [Test] public void BackgroundImageNoneStoresOneNullLayer()
    {
        var style = PropertyCases.Apply("background-image", "none");
        Assert.AreEqual(0, style.Backgrounds.Length);
        Assert.AreEqual(1, style.BackgroundLists.Images.Length);
        Assert.IsNull(style.BackgroundLists.Images[0]);
    }

    [Test] public void BackgroundImageUrlMakesOneLayer()
    {
        var style = PropertyCases.Apply("background-image", "url(pic.png)");
        Assert.AreEqual(1, style.Backgrounds.Length);
        Assert.AreEqual("pic.png", ((UrlImage)style.Backgrounds[0].Image).Address);
    }

    [Test] public void BackgroundImagesRepeatSizesCyclically()
    {
        var style = PropertyCases.Apply("background-image", "url(a.png), url(b.png), url(c.png)");
        style.BackgroundLists = style.BackgroundLists with { Sizes = [(BackgroundSizeMode.Cover, Length.Auto, Length.Auto), (BackgroundSizeMode.Explicit, Length.FromPx(10f), Length.FromPx(20f))] };
        var layers = style.BackgroundLists.ToLayers();
        Assert.AreEqual(3, layers.Length);
        Assert.AreEqual(BackgroundSizeMode.Cover, layers[0].SizeMode);
        Assert.AreEqual(BackgroundSizeMode.Explicit, layers[1].SizeMode);
        Assert.AreEqual(10f, layers[1].SizeX.Px);
        Assert.AreEqual(20f, layers[1].SizeY.Px);
        Assert.AreEqual(BackgroundSizeMode.Cover, layers[2].SizeMode);
    }

    [Test] public void BackgroundSizeAsymmetricAxesStayApart()
    {
        var style = PropertyCases.Apply("background-size", "2em 50%");
        Assert.AreEqual(1, style.BackgroundLists.Sizes.Length);
        Assert.AreEqual(BackgroundSizeMode.Explicit, style.BackgroundLists.Sizes[0].Mode);
        Assert.AreEqual(40f, style.BackgroundLists.Sizes[0].X.Px);
        Assert.AreEqual(50f, style.BackgroundLists.Sizes[0].Y.Percent);
    }

    [Test] public void BackgroundPositionUsesEmForXAndRemForY()
    {
        var style = PropertyCases.Apply("background-position", "1em 2rem");
        Assert.AreEqual(20f, style.BackgroundLists.Positions[0].X.Px);
        Assert.AreEqual(20f, style.BackgroundLists.Positions[0].Y.Px);
    }

    [Test] public void BackgroundPositionNegativeXStaysNegative()
    {
        var style = PropertyCases.Apply("background-position", "-10px 30px");
        Assert.AreEqual(-10f, style.BackgroundLists.Positions[0].X.Px);
        Assert.AreEqual(30f, style.BackgroundLists.Positions[0].Y.Px);
    }

    [Test] public void BackgroundRepeatAxesAreSeparate()
    {
        var style = PropertyCases.Apply("background-repeat", "repeat-x");
        Assert.AreEqual(BackgroundRepeat.Repeat, style.BackgroundLists.Repeats[0].X);
        Assert.AreEqual(BackgroundRepeat.NoRepeat, style.BackgroundLists.Repeats[0].Y);
    }

    [Test] public void BackgroundShorthandFullLayer()
    {
        var style = PropertyCases.Apply("background", "url(pic.png) no-repeat 20px 10px / 200px 100px red");
        Assert.AreEqual(Color4.FromHex(0xFF0000), style.BackgroundColor);
        Assert.AreEqual(1, style.Backgrounds.Length);
        var layer = style.Backgrounds[0];
        Assert.AreEqual("pic.png", ((UrlImage)layer.Image).Address);
        Assert.AreEqual(BackgroundRepeat.NoRepeat, layer.RepeatX);
        Assert.AreEqual(20f, layer.PositionX.Px);
        Assert.AreEqual(10f, layer.PositionY.Px);
        Assert.AreEqual(200f, layer.SizeX.Px);
        Assert.AreEqual(100f, layer.SizeY.Px);
    }

    /// <summary>Background shorthand omitted parts reset.</summary>
    [TestCase("red", 0f, 0f, 0f)]
    [TestCase("url(a.png)", 0f, 0f, 0f)]
    [TestCase("50% 50%", 50f, 50f, 0f)]
    public void BackgroundShorthandOmittedPartsReset(string value, float x, float y, float zUnused)
    {
        var style = PropertyCases.Apply("background", value);
        if (value == "red") Assert.AreEqual(Color4.FromHex(0xFF0000), style.BackgroundColor);
        else Assert.AreEqual(Color4.Transparent, style.BackgroundColor);
        Assert.AreEqual(x, style.BackgroundLists.Positions[0].X.Percent + style.BackgroundLists.Positions[0].X.Px);
        Assert.AreEqual(y, style.BackgroundLists.Positions[0].Y.Percent + style.BackgroundLists.Positions[0].Y.Px);
    }

    [Test] public void BackgroundShorthandOrderFree()
    {
        var a = PropertyCases.Apply("background", "red url(a.png) 10px 20px");
        var b = PropertyCases.Apply("background", "url(a.png) 10px 20px red");
        Assert.AreEqual(Color4.FromHex(0xFF0000), a.BackgroundColor);
        Assert.AreEqual(Color4.FromHex(0xFF0000), b.BackgroundColor);
        Assert.AreEqual("a.png", ((UrlImage)a.Backgrounds[0].Image).Address);
        Assert.AreEqual("a.png", ((UrlImage)b.Backgrounds[0].Image).Address);
        Assert.AreEqual(10f, a.Backgrounds[0].PositionX.Px);
        Assert.AreEqual(20f, b.Backgrounds[0].PositionY.Px);
    }

    [Test] public void GradientImageComparesByStops()
    {
        var a = PropertyCases.Apply("background-image", "linear-gradient(red, blue)");
        var b = PropertyCases.Apply("background-image", "linear-gradient(red, blue)");
        var c = PropertyCases.Apply("background-image", "linear-gradient(red, green)");
        Assert.AreEqual(1, a.Backgrounds.Length);
        Assert.IsTrue(Equals(a.Backgrounds[0].Image, b.Backgrounds[0].Image));
        Assert.IsFalse(Equals(a.Backgrounds[0].Image, c.Backgrounds[0].Image));
    }

    /// <summary>Object fit values.</summary>
    [TestCase("cover", ObjectFit.Cover)]
    [TestCase("contain", ObjectFit.Contain)]
    [TestCase("none", ObjectFit.None)]
    [TestCase("fill", ObjectFit.Fill)]
    public void ObjectFitValues(string value, ObjectFit expected)
        => Assert.AreEqual(expected, PropertyCases.Apply("object-fit", value).ObjectFit);

    /// <summary>Image rendering values.</summary>
    [TestCase("pixelated", true)]
    [TestCase("crisp-edges", true)]
    [TestCase("auto", false)]
    public void ImageRenderingValues(string value, bool expected)
        => Assert.AreEqual(expected, PropertyCases.Apply("image-rendering", value).ImagePixelated);

    [Test] public void AMaskIsOneGradient()
        => Assert.IsInstanceOf<GradientImage>(PropertyCases.Apply("mask-image", "linear-gradient(black, transparent)").Masks[0].Image);

    [TestCase("url(mask.png)")]
    [TestCase("linear-gradient(black, transparent), linear-gradient(black, transparent)")]
    public void MasksThatWouldNotShowAreRefused(string value) => Assert.IsFalse(PropertyCases.Accepts("mask-image", value));

    [Test] public void MaskImageNoneIsEmpty()
        => Assert.AreEqual(0, PropertyCases.Apply("mask-image", "none").Masks.Length);

    /// <summary>Mask shorthands.</summary>
    [TestCase("mask")]
    [TestCase("-webkit-mask")]
    [TestCase("-webkit-mask-image")]
    public void MaskShorthands(string name)
    {
        var style = PropertyCases.Apply(name, "linear-gradient(black, transparent)");
        Assert.AreEqual(1, style.Masks.Length);
        Assert.IsInstanceOf<GradientImage>(style.Masks[0].Image);
    }

    [Test] public void BoxShadowAsymmetricOffsets()
    {
        var style = PropertyCases.Apply("box-shadow", "4px 8px 2px 1px red");
        Assert.AreEqual(1, style.BoxShadows.Length);
        var s = style.BoxShadows[0];
        Assert.AreEqual(4f, s.OffsetX);
        Assert.AreEqual(8f, s.OffsetY);
        Assert.AreEqual(2f, s.Blur);
        Assert.AreEqual(1f, s.Spread);
        Assert.AreEqual(Color4.FromHex(0xFF0000), s.Color);
        Assert.IsFalse(s.Inset);
    }

    [Test] public void BoxShadowNegativeOffsetsKeepSigns()
    {
        var style = PropertyCases.Apply("box-shadow", "-4px -8px");
        Assert.AreEqual(-4f, style.BoxShadows[0].OffsetX);
        Assert.AreEqual(-8f, style.BoxShadows[0].OffsetY);
        Assert.AreEqual(PropertyCases.Context.CurrentColor, style.BoxShadows[0].Color);
    }

    [Test] public void BoxShadowNoneIsEmpty()
        => Assert.AreEqual(0, PropertyCases.Apply("box-shadow", "none").BoxShadows.Length);

    [Test] public void BoxShadowInsetFirstOrLast()
    {
        Assert.IsTrue(PropertyCases.Apply("box-shadow", "inset 1px 2px").BoxShadows[0].Inset);
        Assert.IsTrue(PropertyCases.Apply("box-shadow", "1px 2px inset").BoxShadows[0].Inset);
    }

    [Test] public void ShadowBlendFadesFromNothing()
    {
        var faded = PropertyCases.Blend("box-shadow", "none", "4px 8px 2px red", 0.5f);
        Assert.AreEqual(1, faded.BoxShadows.Length);
        Assert.AreEqual(2f, faded.BoxShadows[0].OffsetX, 0.001f);
        Assert.AreEqual(4f, faded.BoxShadows[0].OffsetY, 0.001f);
        Assert.AreEqual(1f, faded.BoxShadows[0].Blur, 0.001f);
        Assert.AreEqual(0.5f, faded.BoxShadows[0].Color.A, 0.001f);
    }

    [Test] public void ShadowBlendSwitchesOnInsetMismatch()
    {
        var mid = PropertyCases.Blend("box-shadow", "inset 2px 4px", "2px 4px", 0.25f);
        Assert.IsTrue(mid.BoxShadows[0].Inset);
        var late = PropertyCases.Blend("box-shadow", "inset 2px 4px", "2px 4px", 0.75f);
        Assert.IsFalse(late.BoxShadows[0].Inset);
    }

    [TestCase("background-color", "12qw")]
    [TestCase("background-image", "12px")]
    [TestCase("background-size", "cover contain")]
    [TestCase("background-position", "left right")]
    [TestCase("background-repeat", "sometimes")]
    [TestCase("background", "url(a.png) url(b.png)")]
    [TestCase("background", "red, url(a.png) blue")]
    [TestCase("mask-image", "none, url(a.png)")]
    [TestCase("box-shadow", "1px")]
    [TestCase("box-shadow", "1px 2px -3px")]
    [TestCase("box-shadow", "1px 2px 3px 4px 5px")]
    [TestCase("object-fit", "stretch")]
    [TestCase("image-rendering", "smooth")]
    [TestCase("mask", "url(a.png) 10px")]
    public void Refused(string name, string value) => Assert.IsFalse(PropertyCases.Accepts(name, value), $"{name}: {value}");

    [Test] public void HugeSizesDoNotThrow()
    {
        Assert.AreEqual(1e9f, PropertyCases.Apply("background-size", "1e9px").BackgroundLists.Sizes[0].X.Px, 1f);
        Assert.AreEqual(1e9f, PropertyCases.Apply("box-shadow", "1e9px 1e9px").BoxShadows[0].OffsetX, 1f);
    }

    [Test] public void SeededFuzzNeverThrows()
    {
        var rng = new SeededRandom(12345);
        string[] names = ["background-color", "background-image", "background-size", "background-position", "background-repeat", "background", "mask-image", "mask", "box-shadow", "object-fit", "image-rendering"];
        string pool = "abcxyz0123456789px%emremurl(,)/-.,! \t";
        for (int i = 0; i < 2000; i++)
        {
            string name = names[rng.Next(names.Length)];
            var chars = new char[rng.Next(0, 40)];
            for (int j = 0; j < chars.Length; j++) chars[j] = pool[rng.Next(pool.Length)];
            Assert.DoesNotThrow(() => PropertyCases.Accepts(name, new string(chars)));
        }
    }

    [Test] public void ThousandsOfLayersComplete()
    {
        var parts = new string[3000];
        for (int i = 0; i < parts.Length; i++) parts[i] = $"url(img{i}.png)";
        var style = PropertyCases.Apply("background-image", string.Join(", ", parts));
        Assert.AreEqual(3000, style.Backgrounds.Length);
        Assert.AreEqual(3000, style.BackgroundLists.Images.Length);
    }
}
