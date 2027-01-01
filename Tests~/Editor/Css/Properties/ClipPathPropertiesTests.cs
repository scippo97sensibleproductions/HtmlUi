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

    /// <summary>Basic shapes parse; the remaining shapes, fill rules and short polygons are refused, never silently accepted.</summary>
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

    [Test] public void RefusalReportsTheSupportedForms()
    {
        var bag = new DiagnosticBag();
        var block = new DeclarationCompiler(bag).Compile([new Declaration
        {
            Property = "clip-path", Value = "rect(0 0 10px 10px)", Important = false,
            Source = "t.css", Line = 1, Column = 1,
        }]);
        Assert.IsEmpty(block.Properties);
        Assert.That(bag.Items.Count, Is.EqualTo(1));
        Assert.AreEqual("CSS011", bag.Items[0].Code);
        StringAssert.Contains("circle(", bag.Items[0].Hint);
    }

    [TestCase("circle(40%)", 100f, 100f, 64)]
    [TestCase("circle(20px at 25% 75%)", 200f, 100f, 64)]
    [TestCase("ellipse(30px 10px)", 200f, 100f, 64)]
    [TestCase("ellipse(50% 50% at center center)", 200f, 100f, 64)]
    [TestCase("inset(10px)", 100f, 80f, 4)]
    [TestCase("inset(10px 20px)", 100f, 80f, 4)]
    [TestCase("inset(10% 20% 30% 40%)", 100f, 100f, 4)]
    public void BasicShapesParseAndResolve(string value, float width, float height, int points)
    {
        var clip = PropertyCases.Apply("clip-path", value).ClipPath;
        Assert.AreEqual(points, clip.Resolve(width, height).Length, value);
    }

    [Test] public void CircleCentreAndInsetResolve()
    {
        var circle = PropertyCases.Apply("clip-path", "circle(20px at 25% 75%)").ClipPath.Resolve(200f, 100f);
        float maxX = 0f, minY = float.MaxValue;
        foreach (var point in circle) { maxX = Math.Max(maxX, point.X); minY = Math.Min(minY, point.Y); }
        Assert.That(maxX, Is.EqualTo(70f).Within(1f)); // centre 50 + radius 20
        Assert.That(minY, Is.EqualTo(55f).Within(1f)); // centre 75 - radius 20
        var inset = PropertyCases.Apply("clip-path", "inset(10px 20px)").ClipPath.Resolve(100f, 80f);
        Assert.AreEqual(20f, inset[0].X);
        Assert.AreEqual(10f, inset[0].Y);
        Assert.AreEqual(80f, inset[2].X);
        Assert.AreEqual(70f, inset[2].Y);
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
