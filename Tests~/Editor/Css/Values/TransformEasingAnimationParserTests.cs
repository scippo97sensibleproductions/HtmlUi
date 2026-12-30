using System.Collections.Immutable;
using System;
using NUnit.Framework;
using HtmlUi.Css;

namespace HtmlUi.Tests.Css.Values;

/// <summary>Guards motion values because a wrong easing or transform order changes animation timing visibly.</summary>
[TestFixture]
internal sealed class TransformEasingAnimationParserTests
{
    /// <summary>Ctx.</summary>
    private static ValueContext Ctx() => new ValueContext(16f, 16f, 800f, 600f, Color4.Black);

    /// <summary>Translate and scale.</summary>
    [Test]
    public void TranslateAndScale()
    {
        Assert.IsTrue(TransformParser.TryParse("translate(10px, 20%) scale(2)", Ctx(), out ImmutableArray<TransformFunction> fns));
        Assert.AreEqual(2, fns.Length);
        Assert.IsInstanceOf<TranslateFunction>(fns[0]);
        Assert.AreEqual(10f, ((TranslateFunction)fns[0]).X.Px, 0.001f);
        Assert.AreEqual(20f, ((TranslateFunction)fns[0]).Y.Percent, 0.001f);
        Assert.AreEqual(new ScaleFunction(2f, 2f), fns[1]);
    }

    /// <summary>Translate axes.</summary>
    [Test]
    public void TranslateAxes()
    {
        Assert.IsTrue(TransformParser.TryParse("translateX(5px) translateY(7px)", Ctx(), out ImmutableArray<TransformFunction> fns));
        Assert.AreEqual(5f, ((TranslateFunction)fns[0]).X.Px, 0.001f);
        Assert.AreEqual(7f, ((TranslateFunction)fns[1]).Y.Px, 0.001f);
    }

    /// <summary>Rotate turn.</summary>
    [Test]
    public void RotateTurn()
    {
        Assert.IsTrue(TransformParser.TryParse("rotate(1turn)", Ctx(), out ImmutableArray<TransformFunction> fns));
        Assert.AreEqual(new RotateFunction(360f), fns[0]);
    }

    /// <summary>Space separated args rejected.</summary>
    [Test]
    public void SpaceSeparatedArgsRejected()
    {
        Assert.IsFalse(TransformParser.TryParse("scale(1 2)", Ctx(), out _));
        Assert.IsFalse(TransformParser.TryParse("translate(10px 5px)", Ctx(), out _));
        Assert.IsTrue(TransformParser.TryParse("translate(10px, 5px)", Ctx(), out ImmutableArray<TransformFunction> fns));
        Assert.AreEqual(10f, ((TranslateFunction)fns[0]).X.Px, 0.001f);
        Assert.AreEqual(5f, ((TranslateFunction)fns[0]).Y.Px, 0.001f);
    }

    /// <summary>Skew x.</summary>
    [Test]
    public void SkewX()
    {
        Assert.IsTrue(TransformParser.TryParse("skewX(-10deg)", Ctx(), out ImmutableArray<TransformFunction> fns));
        Assert.AreEqual(new SkewFunction(-10f, 0f), fns[0]);
    }

    /// <summary>Skew two angles matrix.</summary>
    [Test]
    public void SkewTwoAnglesMatrix()
    {
        Assert.IsTrue(TransformParser.TryParse("skew(10deg, 20deg)", Ctx(), out ImmutableArray<TransformFunction> fns));
        Assert.AreEqual(1, fns.Length);
        Assert.AreEqual(new SkewFunction(10f, 20f), fns[0]);
        Assert.AreEqual(1f, fns[0].ToMatrix(0f, 0f).A, 0.001f);
        Assert.AreEqual((float)Math.Tan(20 * Math.PI / 180), fns[0].ToMatrix(0f, 0f).B, 0.001f);
        Assert.AreEqual((float)Math.Tan(10 * Math.PI / 180), fns[0].ToMatrix(0f, 0f).C, 0.001f);
        Assert.AreEqual(1f, fns[0].ToMatrix(0f, 0f).D, 0.001f);
        Assert.IsTrue(TransformParser.TryParse("skew(-10deg)", Ctx(), out ImmutableArray<TransformFunction> single));
        Assert.AreEqual(new SkewFunction(-10f, 0f), single[0]);
    }

    /// <summary>Translate keyword rejected.</summary>
    [Test]
    public void TranslateKeywordRejected()
    {
        Assert.IsFalse(TransformParser.TryParse("translate(auto)", Ctx(), out _));
        Assert.IsFalse(TransformParser.TryParse("translateX(min-content)", Ctx(), out _));
        Assert.IsFalse(TransformParser.TryParse("translateY(none)", Ctx(), out _));
    }

    /// <summary>Bare zero iteration and negative rejected.</summary>
    [Test]
    public void BareZeroIterationAndNegativeRejected()
    {
        Assert.IsTrue(AnimationParser.TryParseAnimations("x 1s 0", out ImmutableArray<AnimationSpec> specs));
        Assert.AreEqual(0f, specs[0].Iterations, 0.001f);
        Assert.IsFalse(AnimationParser.TryParseAnimations("x 1s -1", out _));
    }

    /// <summary>Matrix.</summary>
    [Test]
    public void Matrix()
    {
        Assert.IsTrue(TransformParser.TryParse("matrix(1, 0, 0, 1, 10, 20)", Ctx(), out ImmutableArray<TransformFunction> fns));
        Assert.AreEqual(new MatrixFunction(new Affine2D(1f, 0f, 0f, 1f, 10f, 20f)), fns[0]);
    }

    /// <summary>Transform none empty.</summary>
    [Test]
    public void TransformNoneEmpty()
    {
        Assert.IsTrue(TransformParser.TryParse("none", Ctx(), out ImmutableArray<TransformFunction> fns));
        Assert.AreEqual(0, fns.Length);
    }

    /// <summary>Easing keywords.</summary>
    [Test]
    public void EasingKeywords()
    {
        Assert.IsTrue(EasingParser.TryParse("linear", out Easing a));
        Assert.AreEqual(EasingKind.Linear, a.Kind);
        Assert.IsTrue(EasingParser.TryParse("ease-in-out", out Easing b));
        Assert.AreEqual(EasingKind.CubicBezier, b.Kind);
        Assert.IsTrue(EasingParser.TryParse("step-start", out Easing c));
        Assert.AreEqual(1, c.StepCount);
        Assert.IsTrue(c.StepStart);
        Assert.IsTrue(EasingParser.TryParse("step-end", out Easing d));
        Assert.IsFalse(d.StepStart);
    }

    /// <summary>Bezier and steps.</summary>
    [Test]
    public void BezierAndSteps()
    {
        Assert.IsTrue(EasingParser.TryParse("cubic-bezier(0.25, 0.1, 0.25, 1)", out Easing a));
        Assert.AreEqual(0.25f, a.X1, 0.001f);
        Assert.IsTrue(EasingParser.TryParse("steps(3)", out Easing b));
        Assert.AreEqual(3, b.StepCount);
        Assert.IsFalse(b.StepStart);
        Assert.IsTrue(EasingParser.TryParse("steps(4, jump-start)", out Easing c));
        Assert.IsTrue(c.StepStart);
        Assert.IsFalse(EasingParser.TryParse("cubic-bezier(2, 0, 0, 1)", out _));
    }

    /// <summary>Animation required trail.</summary>
    [Test]
    public void AnimationRequiredTrail()
    {
        Assert.IsTrue(AnimationParser.TryParseAnimations("trail .36s steps(3) .12s infinite", out ImmutableArray<AnimationSpec> specs));
        Assert.AreEqual(1, specs.Length);
        Assert.AreEqual("trail", specs[0].Name);
        Assert.AreEqual(0.36f, specs[0].Duration, 0.001f);
        Assert.AreEqual(0.12f, specs[0].Delay, 0.001f);
        Assert.AreEqual(3, specs[0].Easing.StepCount);
        Assert.IsTrue(float.IsPositiveInfinity(specs[0].Iterations));
    }

    /// <summary>Animation required blink.</summary>
    [Test]
    public void AnimationRequiredBlink()
    {
        Assert.IsTrue(AnimationParser.TryParseAnimations("blink .5s steps(1) infinite", out ImmutableArray<AnimationSpec> specs));
        Assert.AreEqual("blink", specs[0].Name);
        Assert.AreEqual(0.5f, specs[0].Duration, 0.001f);
        Assert.AreEqual(1, specs[0].Easing.StepCount);
    }

    /// <summary>Animation full shorthand.</summary>
    [Test]
    public void AnimationFullShorthand()
    {
        Assert.IsTrue(AnimationParser.TryParseAnimations("spin 2s ease-in-out 0.5s 3 alternate forwards paused", out ImmutableArray<AnimationSpec> specs));
        Assert.AreEqual(3f, specs[0].Iterations, 0.001f);
        Assert.IsTrue(specs[0].Alternate);
        Assert.IsTrue(specs[0].FillForwards);
        Assert.IsTrue(specs[0].Paused);
    }

    /// <summary>Transition shorthand.</summary>
    [Test]
    public void TransitionShorthand()
    {
        Assert.IsTrue(AnimationParser.TryParseTransitions("opacity .3s ease .1s, transform 200ms linear", out ImmutableArray<TransitionSpec> specs));
        Assert.AreEqual(2, specs.Length);
        Assert.AreEqual("opacity", specs[0].Property);
        Assert.AreEqual(0.3f, specs[0].Duration, 0.001f);
        Assert.AreEqual(0.1f, specs[0].Delay, 0.001f);
        Assert.AreEqual("transform", specs[1].Property);
        Assert.AreEqual(0.2f, specs[1].Duration, 0.001f);
    }

    /// <summary>Seeded fuzz: never Throws - never throws and stays bounded.</summary>
    [Test]
    public void FuzzNeverThrows()
    {
        var rng = new SeededRandom(555);
        string alphabet = "translatexyscalrotkewmb0123456789degpx%(,),.sinfea-";
        for (int i = 0; i < 200; i++)
        {
            int len = rng.Next(0, 36);
            var chars = new char[len];
            for (int j = 0; j < len; j++) chars[j] = alphabet[rng.Next(alphabet.Length)];
            string input = new string(chars);
            Assert.DoesNotThrow(() => TransformParser.TryParse(input, Ctx(), out _));
            Assert.DoesNotThrow(() => EasingParser.TryParse(input, out _));
            Assert.DoesNotThrow(() => AnimationParser.TryParseAnimations(input, out _));
            Assert.DoesNotThrow(() => AnimationParser.TryParseTransitions(input, out _));
        }
    }

    /// <summary>Steep curves are where the solver leaves Newton's steps; compared with plain bisection.</summary>
    [Test]
    public void SteepEasingCurvesAreSolvedExactly()
    {
        foreach (var (x1, x2) in new[] { (1f, 0f), (0.95f, 0.05f), (0f, 0f), (1f, 1f), (0f, 1f), (0.9f, 0.1f) })
        {
            Assert.IsTrue(EasingParser.TryParse(System.FormattableString.Invariant($"cubic-bezier({x1}, 0, {x2}, 1)"), out Easing easing));
            for (int i = 1; i < 200; i++)
            {
                double t = i / 200.0, lo = 0, hi = 1;
                for (int k = 0; k < 50; k++) { double u = (lo + hi) / 2; if (Curve(u, x1, x2) < t) lo = u; else hi = u; }
                Assert.AreEqual(Curve(lo, 0, 1), easing.Evaluate((float)t), 0.01, $"cubic-bezier({x1}, 0, {x2}, 1) at {t}");
            }
        }
    }

    private static double Curve(double u, double a, double b) => 3 * (1 - u) * (1 - u) * u * a + 3 * (1 - u) * u * u * b + u * u * u;
}
