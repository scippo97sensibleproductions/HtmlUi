using HtmlUi.Css;
using System;
using HtmlUi.Paint;
using NUnit.Framework;

namespace HtmlUi.Tests.Paint.Display;

/// <summary>Affine composition and inversion against hand-computed values.</summary>
[TestFixture]
internal sealed class AffineTests
{
    private static void Near(float a, float b) => Assert.That(a, Is.EqualTo(b).Within(0.001f));

    [Test]
    public void IdentityLeavesPoints() => Assert.That(Affine2D.Identity.TransformPoint(3f, 7f), Is.EqualTo((3f, 7f)));

    /// <summary>Translate shifts.</summary>
    [Test]
    public void TranslateShifts()
    {
        var p = Affine2D.Translate(10f, -4f).TransformPoint(1f, 2f);
        Assert.That(p, Is.EqualTo((11f, -2f)));
    }

    /// <summary>Scale multiplies.</summary>
    [Test]
    public void ScaleMultiplies()
    {
        var p = Affine2D.Scale(2f, 3f).TransformPoint(4f, 5f);
        Assert.That(p, Is.EqualTo((8f, 15f)));
    }

    /// <summary>Rotate90 clockwise in y down.</summary>
    [Test]
    public void Rotate90ClockwiseInYDown()
    {
        // CSS rotate(90deg) in y-down: +x maps to +y, +y maps to -x.
        var m = Affine2D.RotateDegrees(90f);
        var px = m.TransformPoint(1f, 0f);
        Near(px.X, 0f); Near(px.Y, 1f);
        var py = m.TransformPoint(0f, 1f);
        Near(py.X, -1f); Near(py.Y, 0f);
    }

    /// <summary>Multiply applies right first.</summary>
    [Test]
    public void MultiplyAppliesRightFirst()
    {
        // Translate(10,0) * Scale(2,2): point (1,1) -> scaled (2,2) -> translated (12,2).
        var m = Affine2D.Translate(10f, 0f).Multiply(Affine2D.Scale(2f, 2f));
        Assert.That(m.TransformPoint(1f, 1f), Is.EqualTo((12f, 2f)));
        // Opposite order: (1,1) -> translated (11,1) -> scaled (22,2).
        var m2 = Affine2D.Scale(2f, 2f).Multiply(Affine2D.Translate(10f, 0f));
        Assert.That(m2.TransformPoint(1f, 1f), Is.EqualTo((22f, 2f)));
    }

    /// <summary>Invert round trips.</summary>
    [Test]
    public void InvertRoundTrips()
    {
        var m = Affine2D.Translate(5f, -3f).Multiply(Affine2D.Scale(2f, 4f)).Multiply(Affine2D.RotateDegrees(30f));
        var inv = m.Invert();
        var p = m.TransformPoint(7f, 9f);
        var q = inv.TransformPoint(p.X, p.Y);
        Near(q.X, 7f); Near(q.Y, 9f);
    }

    /// <summary>Singular invert returns identity.</summary>
    [Test]
    public void SingularInvertReturnsIdentity()
    {
        var m = Affine2D.Scale(0f, 1f);
        Assert.That(m.Determinant, Is.EqualTo(0f));
        Assert.That(m.Invert(), Is.EqualTo(Affine2D.Identity));
    }

    /// <summary>Uniform scale ignores singularity.</summary>
    [Test]
    public void UniformScaleIgnoresSingularity()
    {
        Assert.That(Affine2D.Scale(2f, 3f).UniformScale, Is.EqualTo(MathF.Sqrt(6f)).Within(0.001f));
        Assert.That(Affine2D.Scale(0f, 1f).UniformScale, Is.EqualTo(0f));
    }

    /// <summary>Pure translation detection.</summary>
    [Test]
    public void PureTranslationDetection()
    {
        Assert.That(Affine2D.Translate(3f, 4f).IsPureTranslation, Is.True);
        Assert.That(Affine2D.Scale(2f, 1f).IsPureTranslation, Is.False);
        Assert.That(Affine2D.RotateDegrees(15f).IsPureTranslation, Is.False);
    }

    /// <summary>Determinant of known matrix.</summary>
    [Test]
    public void DeterminantOfKnownMatrix()
    {
        // a=2,b=1,c=3,d=4 -> 2*4-1*3=5.
        Assert.That(new Affine2D(2f, 1f, 3f, 4f, 0f, 0f).Determinant, Is.EqualTo(5f));
    }
}
