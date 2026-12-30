using System;
using System.Linq;
using HtmlUi.Css;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Properties;

/// <summary>Transform properties: parsing, refusal of bad values, and blending.</summary>
internal sealed class TransformPropertiesTests
{
    /// <summary>Transform none gives an empty list.</summary>
    [Test]
    public void TransformNoneGivesAnEmptyList()
    {
        var style = PropertyCases.Apply("transform", "none");
        Assert.AreEqual(0, style.Transform.Length);
    }

    /// <summary>Transform parses each function kind.</summary>
    [Test]
    public void TransformParsesEachFunctionKind()
    {
        var a = PropertyCases.Apply("transform", "translate(10px, 20px)").Transform;
        Assert.AreEqual(1, a.Length);
        Assert.AreEqual(new TranslateFunction(Length.FromPx(10f), Length.FromPx(20f)), a[0]);

        var skew = PropertyCases.Apply("transform", "skewx(30deg)").Transform;
        Assert.AreEqual(new SkewFunction(30f, 0f), skew[0]);

        var mat = PropertyCases.Apply("transform", "matrix(1, 0, 0, 1, 40, -7)").Transform;
        Assert.AreEqual(new MatrixFunction(new Affine2D(1f, 0f, 0f, 1f, 40f, -7f)), mat[0]);
    }

    /// <summary>Transform keeps x before y and order right.</summary>
    [Test]
    public void TransformKeepsXBeforeYAndOrderRight()
    {
        var fns = PropertyCases.Apply("transform", "translate(3px, 9px) rotate(10deg) scale(2, 5)").Transform;
        Assert.AreEqual(new TransformFunction[] { new TranslateFunction(Length.FromPx(3f), Length.FromPx(9f)), new RotateFunction(10f), new ScaleFunction(2f, 5f) }, fns);
    }

    [TestCase("translate", "translate(1px, 2px, 3px)")]
    [TestCase("transform", "translate(1px 2px)")]
    [TestCase("transform", "matrix(1, 2)")]
    [TestCase("transform-origin", "left 10px top 5px")]
    [TestCase("transform-origin", "10px 20px 30px")]
    [TestCase("translate", "10px 20px 30px")]
    [TestCase("scale", "1 2 3")]
    [TestCase("rotate", "45deg 90deg")]
    public void RefusedValues(string name, string value) => Assert.IsFalse(PropertyCases.Accepts(name, value));

    /// <summary>Translate reads percent and units.</summary>
    [Test]
    public void TranslateReadsPercentAndUnits()
    {
        var single = PropertyCases.Apply("translate", "50%");
        Assert.AreEqual((Length.FromPercent(50f), Length.Zero), (single.TranslateX, single.TranslateY));

        var units = PropertyCases.Apply("translate", "1em 2rem");
        Assert.AreEqual((Length.FromPx(20f), Length.FromPx(20f)), (units.TranslateX, units.TranslateY));

        var mixed = PropertyCases.Apply("translate", "-10px 1vh");
        Assert.AreEqual((Length.FromPx(-10f), Length.FromPx(5f)), (mixed.TranslateX, mixed.TranslateY));
    }

    /// <summary>Rotate reads angles.</summary>
    [Test]
    public void RotateReadsAngles()
    {
        Assert.AreEqual(90f, PropertyCases.Apply("rotate", "0.25turn").Rotate);
        Assert.AreEqual(-30f, PropertyCases.Apply("rotate", "-30deg").Rotate);
        Assert.AreEqual(0f, PropertyCases.Apply("rotate", "none").Rotate);
    }

    /// <summary>Scale reads one and two values.</summary>
    [Test]
    public void ScaleReadsOneAndTwoValues()
    {
        var one = PropertyCases.Apply("scale", "2");
        Assert.AreEqual((2f, 2f), (one.ScaleX, one.ScaleY));

        var two = PropertyCases.Apply("scale", "150% 0.5");
        Assert.AreEqual((1.5f, 0.5f), (two.ScaleX, two.ScaleY));

        var none = PropertyCases.Apply("scale", "none");
        Assert.AreEqual((1f, 1f), (none.ScaleX, none.ScaleY));
    }

    /// <summary>Origin reads keywords and lengths.</summary>
    [Test]
    public void OriginReadsKeywordsAndLengths()
    {
        var center = PropertyCases.Apply("transform-origin", "center");
        Assert.AreEqual((Length.FromPercent(50f), Length.FromPercent(50f)), (center.TransformOriginX, center.TransformOriginY));

        var corner = PropertyCases.Apply("transform-origin", "left top");
        Assert.AreEqual((Length.FromPercent(0f), Length.FromPercent(0f)), (corner.TransformOriginX, corner.TransformOriginY));

        var lengths = PropertyCases.Apply("transform-origin", "10px 35%");
        Assert.AreEqual((Length.FromPx(10f), Length.FromPercent(35f)), (lengths.TransformOriginX, lengths.TransformOriginY));

        var em = PropertyCases.Apply("transform-origin", "1em 2rem");
        Assert.AreEqual((Length.FromPx(20f), Length.FromPx(20f)), (em.TransformOriginX, em.TransformOriginY));
    }

    /// <summary>Blending reaches halfway points.</summary>
    [Test]
    public void BlendingReachesHalfwayPoints()
    {
        var mid = PropertyCases.Blend("rotate", "0deg", "90deg", 0.5f);
        Assert.AreEqual(45f, mid.Rotate);

        var t = PropertyCases.Blend("translate", "0px 0px", "20px 60px", 0.5f);
        Assert.AreEqual((Length.FromPx(10f), Length.FromPx(30f)), (t.TranslateX, t.TranslateY));
    }

    /// <summary>Transform blending uses neutral functions.</summary>
    [Test]
    public void TransformBlendingUsesNeutralFunctions()
    {
        var a = PropertyCases.Apply("transform", "translate(10px, 20px) scale(2, 4)");
        var b = PropertyCases.Apply("transform", "none");
        var result = a.Clone();
        PropertyTable.TryGet("transform", out var handler);
        var longhand = (LonghandHandler)handler;
        longhand.Blend(b, a, 0.5f, result);
        Assert.AreEqual(new TransformFunction[] { new TranslateFunction(Length.FromPx(5f), Length.FromPx(10f)), new ScaleFunction(1.5f, 2.5f) }, result.Transform);
    }

    /// <summary>Transform blends functions of the same kind.</summary>
    [TestCase("skewX(10deg)", "skewY(20deg)", "skew(5deg, 10deg)")]
    [TestCase("rotate(10deg)", "none", "rotate(5deg)")]
    [TestCase("matrix(1, 0, 0, 1, 10, 0)", "none", "matrix(1, 0, 0, 1, 5, 0)")]
    public void TransformBlendsFunctionsOfTheSameKind(string from, string to, string middle)
    {
        var a = PropertyCases.Apply("transform", from);
        var result = a.Clone();
        PropertyTable.TryGet("transform", out var handler);
        ((LonghandHandler)handler).Blend(a, PropertyCases.Apply("transform", to), 0.5f, result);
        Assert.AreEqual(PropertyCases.Apply("transform", middle).Transform, result.Transform);
    }

    /// <summary>Transform blending switches on mismatched lists.</summary>
    [Test]
    public void TransformBlendingSwitchesOnMismatchedLists()
    {
        var a = PropertyCases.Apply("transform", "translate(10px, 0px)");
        var b = PropertyCases.Apply("transform", "translate(10px, 0px) rotate(90deg)");
        var result = a.Clone();
        PropertyTable.TryGet("transform", out var handler);
        var longhand = (LonghandHandler)handler;
        longhand.Blend(a, b, 0.25f, result);
        Assert.AreEqual(1, result.Transform.Length);
        longhand.Blend(a, b, 0.75f, result);
        Assert.AreEqual(2, result.Transform.Length);
    }

    /// <summary>Seeded fuzz: never Throws And Always Answers - never throws and stays bounded.</summary>
    [Test]
    public void SeededFuzzNeverThrowsAndAlwaysAnswers()
    {
        var rng = new SeededRandom(12345);
        string[] names = { "transform", "translate", "rotate", "scale", "transform-origin" };
        char[] alphabet = "pxem%degturnabcXYZ0123456789.,()+- ".ToCharArray();
        for (int i = 0; i < 4000; i++)
        {
            int len = rng.Next(0, 40);
            var chars = new char[len];
            for (int j = 0; j < len; j++) chars[j] = alphabet[rng.Next(alphabet.Length)];
            string value = new string(chars);
            foreach (string name in names)
            {
                bool accepted;
                try { accepted = PropertyCases.Accepts(name, value); }
                catch (Exception ex) when (ex is not AssertionException) { Assert.Fail($"{name}: '{value}' threw {ex.GetType().Name}"); return; }
                if (accepted)
                {
                    var style = PropertyCases.Apply(name, value);
                    Assert.IsNotNull(style);
                }
            }
        }
    }

    /// <summary>Load many values completes.</summary>
    [Test]
    public void LoadManyValuesCompletes()
    {
        for (int i = 0; i < 3000; i++)
        {
            float x = i % 97;
            float y = i % 61;
            float angle = i % 360;
            var s = PropertyCases.Apply("translate", $"{x}px {y}px");
            Assert.AreEqual((Length.FromPx(x), Length.FromPx(y)), (s.TranslateX, s.TranslateY));
            var r = PropertyCases.Apply("rotate", $"{angle}deg");
            Assert.AreEqual(angle, r.Rotate);
            var t = PropertyCases.Apply("transform", $"translate({x}px, {y}px) rotate({angle}deg) scale(2, 3)");
            Assert.AreEqual(3, t.Transform.Length);
            Assert.AreEqual(new RotateFunction(angle), t.Transform[1]);
        }
    }
}
