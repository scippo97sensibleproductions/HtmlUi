using System;
using HtmlUi.Css;
using HtmlUi.Dom;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Properties;

/// <summary>clip-path values: none, polygons of at least three points, and everything else refused.</summary>
internal sealed class ClipPathPropertiesTests
{
    [Test] public void NoneIsEmpty()
        => Assert.IsTrue(PropertyCases.Apply("clip-path", "none").ClipPath.IsNone);

    [Test] public void TriangleParses()
    {
        var clip = PropertyCases.Apply("clip-path", "polygon(50% 0, 100% 100%, 0 100%)").ClipPath;
        Assert.AreEqual(3, clip.Points.Length);
        Assert.AreEqual(50f, clip.Points[0].X.Percent);
        Assert.AreEqual(0f, clip.Points[0].Y.Px);
        Assert.AreEqual(100f, clip.Points[1].X.Percent);
        Assert.AreEqual(100f, clip.Points[1].Y.Percent);
        Assert.AreEqual(0f, clip.Points[2].X.Px);
        Assert.AreEqual(100f, clip.Points[2].Y.Percent);
    }

    [Test] public void LengthsResolveAgainstTheBorderBox()
    {
        var clip = PropertyCases.Apply("clip-path", "polygon(10px 20%, 50% 30px, 0 5px)").ClipPath;
        var resolved = clip.Resolve(200f, 400f);
        Assert.AreEqual((10f, 80f), resolved[0]);
        Assert.AreEqual((100f, 30f), resolved[1]);
        Assert.AreEqual((0f, 5f), resolved[2]);
    }

    [Test] public void EmUnitsUseTheElementFontSize()
    {
        var clip = PropertyCases.Apply("clip-path", "polygon(1em 0, 2em 0, 0 1em)").ClipPath;
        Assert.AreEqual(20f, clip.Points[0].X.Px);
        Assert.AreEqual(40f, clip.Points[1].X.Px);
        Assert.AreEqual(20f, clip.Points[2].Y.Px);
    }

    [Test] public void MorePointsThanThreeParse()
    {
        var clip = PropertyCases.Apply("clip-path", "polygon(0 0, 10px 0, 10px 10px, 5px 5px, 0 10px)").ClipPath;
        Assert.AreEqual(5, clip.Points.Length);
    }

    /// <summary>Other shapes, fill rules and short polygons are refused, never silently accepted.</summary>
    [TestCase("circle(50%)")]
    [TestCase("ellipse(50% 50%)")]
    [TestCase("inset(10px)")]
    [TestCase("rect(0 0 10px 10px)")]
    [TestCase("xywh(0 0 10px 10px)")]
    [TestCase("path('M0 0L10 10Z')")]
    [TestCase("url(#clip)")]
    [TestCase("margin-box")]
    [TestCase("border-box")]
    [TestCase("polygon(evenodd, 0 0, 10px 0, 0 10px)")]
    [TestCase("polygon(nonzero, 0 0, 10px 0, 0 10px)")]
    public void UnsupportedFormsAreRefused(string value)
        => Assert.IsFalse(PropertyCases.Accepts("clip-path", value), value);

    [TestCase("polygon()")]
    [TestCase("polygon(0 0)")]
    [TestCase("polygon(0 0, 10px 0)")]
    [TestCase("polygon(0 0, 10px 0, 0 10px,)")]
    [TestCase("polygon(0 0 10px 0 0 10px)")]
    [TestCase("polygon(0 0, 10px, 0 10px)")]
    [TestCase("polygon(0 0, 10px 0 0, 0 10px)")]
    [TestCase("polygon(0 0, foo bar, 0 10px)")]
    public void MalformedPolygonsAreRefused(string value)
        => Assert.IsFalse(PropertyCases.Accepts("clip-path", value), value);

    [Test] public void RefusalReportsPolygonAsTheSupportedForm()
    {
        var bag = new DiagnosticBag();
        var block = new DeclarationCompiler(bag).Compile([new Declaration
        {
            Property = "clip-path", Value = "circle(50%)", Important = false,
            Source = "t.css", Line = 1, Column = 1,
        }]);
        Assert.IsEmpty(block.Properties);
        Assert.That(bag.Items.Count, Is.EqualTo(1));
        Assert.AreEqual("CSS011", bag.Items[0].Code);
        StringAssert.Contains("polygon(", bag.Items[0].Hint);
    }

    [Test] public void SupportedFormParsesWithoutDiagnostic()
    {
        var bag = new DiagnosticBag();
        var block = new DeclarationCompiler(bag).Compile([new Declaration
        {
            Property = "clip-path", Value = "polygon(50% 0, 100% 100%, 0 100%)", Important = false,
            Source = "t.css", Line = 1, Column = 1,
        }]);
        Assert.AreEqual(1, block.Properties.Length);
        Assert.AreEqual(0, bag.Items.Count);
    }

    [Test] public void SeededFuzzNeverThrows()
    {
        var rng = new SeededRandom(999);
        string[] names = ["clip-path"];
        string pool = "abcxyz0123456789px%emremurl(,)/-.,! \t";
        for (int i = 0; i < 2000; i++)
        {
            string name = names[rng.Next(names.Length)];
            var chars = new char[rng.Next(0, 40)];
            for (int j = 0; j < chars.Length; j++) chars[j] = pool[rng.Next(pool.Length)];
            Assert.DoesNotThrow(() => PropertyCases.Accepts(name, new string(chars)));
        }
    }
}
