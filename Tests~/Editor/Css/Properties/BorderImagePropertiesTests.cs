using System.Linq;
using HtmlUi.Css;
using HtmlUi.Engine;
using HtmlUi.Tests.Engine;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Properties;

/// <summary>The border-image values, worked out from the CSS rules by hand.</summary>
internal sealed class BorderImagePropertiesTests
{
    private static BorderImage Image(string name, string value) => PropertyCases.Apply(name, value).BorderImage;

    [Test] public void SliceMirrorsMissingSidesAndTakesFillAtEitherEnd()
    {
        var slice = Image("border-image-slice", "10 20% 30");
        Assert.AreEqual(new Edges<Length>(Length.FromPx(10f), Length.FromPercent(20f), Length.FromPx(30f), Length.FromPercent(20f)), slice.Slice);
        Assert.IsFalse(slice.IsFilled);
        Assert.IsTrue(Image("border-image-slice", "fill 10").IsFilled);
        Assert.IsTrue(Image("border-image-slice", "10 20 fill").IsFilled);
    }

    [Test] public void WidthsAreMultiplesLengthsPercentagesOrAuto()
    {
        var width = Image("border-image-width", "2 1em 25% auto").Width;
        Assert.AreEqual(BorderImageLength.Times(2f), width.Top);
        Assert.AreEqual(20f, width.Right.Resolve(5f, 100f, 7f));
        Assert.AreEqual(25f, width.Bottom.Resolve(5f, 100f, 7f));
        Assert.AreEqual(7f, width.Left.Resolve(5f, 100f, 7f));
    }

    [Test] public void TheShorthandReadsItsPartsInAnyOrder()
    {
        foreach (string value in new[] { "url(a.png) 10 fill / 5px / 2 round stretch", "round stretch 10 fill/5px/2 url(a.png)" })
        {
            var image = Image("border-image", value);
            Assert.AreEqual(new UrlImage("a.png"), image.Source);
            Assert.AreEqual(Length.FromPx(10f), image.Slice.Left);
            Assert.IsTrue(image.IsFilled);
            Assert.AreEqual(Length.FromPx(5f), image.Width.Left.Length);
            Assert.AreEqual(2f, image.Outset.Left.Factor);
            Assert.AreEqual((BorderImageRepeat.Round, BorderImageRepeat.Stretch), (image.RepeatX, image.RepeatY));
        }
        Assert.AreEqual(3f, Image("border-image", "url(a.png) 10 / / 3").Outset.Top.Factor);
        Assert.IsInstanceOf<LinearGradient>(Image("border-image", "linear-gradient(red, blue) 1").Source);
        Assert.AreEqual(new UrlImage("runtime:frame"), Image("border-image", "url(runtime:frame) 1").Source);
    }

    [TestCase("border-image-slice", "10px")]
    [TestCase("border-image-slice", "-1")]
    [TestCase("border-image-slice", "fill")]
    [TestCase("border-image-slice", "fill 1 fill")]
    [TestCase("border-image-slice", "1 fill 1")]
    [TestCase("border-image-width", "-1")]
    [TestCase("border-image-width", "-1px")]
    [TestCase("border-image-outset", "10%")]
    [TestCase("border-image-outset", "auto")]
    [TestCase("border-image-repeat", "no-repeat")]
    [TestCase("border-image-repeat", "round round round")]
    [TestCase("border-image-source", "url(a.png), url(b.png)")]
    [TestCase("border-image", "url(a.png) url(b.png)")]
    [TestCase("border-image", "url(a.png) / 10px")]
    [TestCase("border-image", "url(a.png) 10 /")]
    [TestCase("border-image", "url(a.png) 10 / 5px /")]
    [TestCase("border-image", "10 url(a.png) 10")]
    [TestCase("border-image", "round url(a.png) round")]
    public void WrongValuesAreReported(string name, string value)
    {
        Assert.IsFalse(PropertyCases.Accepts(name, value));
        var page = UiPage.Load("t.html", new MemoryLoader().Add("t.html", $"<!doctype html><title>t</title><style>div {{ {name}: {value} }}</style><div></div>"), new NoImages());
        page.SetViewport(100, 100);
        page.Update(0);
        Assert.AreEqual("CSS011", page.Diagnostics.Items.Single().Code);
    }

    [Test] public void SizesBlendAndKeywordsSwitchHalfway()
    {
        Assert.AreEqual(15f, PropertyCases.Blend("border-image-slice", "10", "20", 0.5f).BorderImage.Slice.Top.Px);
        Assert.AreEqual(15f, PropertyCases.Blend("border-image-width", "10px", "20px", 0.5f).BorderImage.Width.Top.Length.Px);
        Assert.IsTrue(PropertyCases.Blend("border-image-width", "10px", "auto", 0.6f).BorderImage.Width.Top.Length.IsAuto);
    }
}
