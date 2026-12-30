using System.Collections.Immutable;
using System;
using System.Collections.Generic;
using NUnit.Framework;
using HtmlUi.Css;

namespace HtmlUi.Tests.Css.Values;

/// <summary>Guards font parsing and variable substitution because text metrics depend on both being exact.</summary>
[TestFixture]
internal sealed class FontAndVariableParserTests
{
    /// <summary>Ctx.</summary>
    private static ValueContext Ctx() => new ValueContext(16f, 16f, 800f, 600f, Color4.Black);

    /// <summary>Families quoted and bare.</summary>
    [Test]
    public void FamiliesQuotedAndBare()
    {
        Assert.IsTrue(FontFamilyParser.TryParse("\"Segoe UI\", Arial, sans-serif", out ImmutableArray<string> families));
        Assert.AreEqual("Segoe UI", families[0]);
        Assert.AreEqual("Arial", families[1]);
        Assert.AreEqual("sans-serif", families[2]);
    }

    /// <summary>Weights.</summary>
    [Test]
    public void Weights()
    {
        Assert.IsTrue(FontWeightParser.TryParse("bold", out int bold));
        Assert.AreEqual(700, bold);
        Assert.IsTrue(FontWeightParser.TryParse("normal", out int normal));
        Assert.AreEqual(400, normal);
        Assert.IsTrue(FontWeightParser.TryParse("600", out int numeric));
        Assert.AreEqual(600, numeric);
        Assert.IsFalse(FontWeightParser.TryParse("heavy", out _));
    }

    /// <summary>Shorthand basic.</summary>
    [Test]
    public void ShorthandBasic()
    {
        Assert.IsTrue(FontShorthandParser.TryParse("bold 16px/1.5 Arial, sans-serif", Ctx(), out float size, out LineHeight lineHeight, out int weight, out bool italic, out ImmutableArray<string> families));
        Assert.AreEqual(16f, size, 0.001f);
        Assert.AreEqual(24f, lineHeight.For(size)!.Value, 0.001f);
        Assert.AreEqual(700, weight);
        Assert.IsFalse(italic);
        Assert.AreEqual("Arial", families[0]);
    }

    /// <summary>Shorthand italic separate line height.</summary>
    [Test]
    public void ShorthandItalicSeparateLineHeight()
    {
        Assert.IsTrue(FontShorthandParser.TryParse("italic 20px / 28px Georgia, serif", Ctx(), out float size, out LineHeight lineHeight, out int weight, out bool italic, out ImmutableArray<string> families));
        Assert.AreEqual(20f, size, 0.001f);
        Assert.AreEqual(28f, lineHeight.For(size)!.Value, 0.001f);
        Assert.IsTrue(italic);
        Assert.AreEqual("Georgia", families[0]);
    }

    /// <summary>Shorthand quoted family.</summary>
    [Test]
    public void ShorthandQuotedFamily()
    {
        Assert.IsTrue(FontShorthandParser.TryParse("16px \"Segoe UI\", sans-serif", Ctx(), out float size, out _, out _, out _, out ImmutableArray<string> families));
        Assert.AreEqual(16f, size, 0.001f);
        Assert.AreEqual("Segoe UI", families[0]);
    }

    /// <summary>Shorthand line height relative to own size.</summary>
    [Test]
    public void ShorthandLineHeightRelativeToOwnSize()
    {
        var ctx = new ValueContext(100f, 16f, 800f, 600f, Color4.Black);
        Assert.IsTrue(FontShorthandParser.TryParse("20px/150% Arial", ctx, out float size, out LineHeight lh, out _, out _, out _));
        Assert.AreEqual(20f, size, 0.001f);
        Assert.AreEqual(30f, lh.For(size)!.Value, 0.001f);
        Assert.IsTrue(FontShorthandParser.TryParse("20px/1.5em Arial", ctx, out _, out LineHeight lh2, out _, out _, out _));
        Assert.AreEqual(30f, lh2.For(size)!.Value, 0.001f);
        Assert.IsTrue(FontShorthandParser.TryParse("calc(10px / 2) Arial", ctx, out float calcSize, out _, out _, out _, out _));
        Assert.AreEqual(5f, calcSize, 0.001f);
        Assert.IsFalse(FontShorthandParser.TryParse("obliquee 16px Arial", ctx, out _, out _, out _, out _, out _));
        Assert.IsFalse(FontShorthandParser.TryParse("9000 16px Arial", ctx, out _, out _, out _, out _, out _));
    }

    /// <summary>Variable exponential expansion fails.</summary>
    [Test]
    public void VariableExponentialExpansionFails()
    {
        var vars = new Dictionary<string, string> { ["--x"] = "var(--x)var(--x)" };
        // Self-cycle via fallback doubling would explode without the length cap.
        var big = new Dictionary<string, string>
        {
            ["--a"] = new string('a', 20000),
            ["--b"] = "var(--a)var(--a)var(--a)var(--a)",
        };
        Assert.IsFalse(VariableResolver.TryResolve(big["--b"], name => big.TryGetValue(name, out string v) ? v : null, out _));
        Assert.IsTrue(VariableResolver.TryResolve("var(--a)", name => big.TryGetValue(name, out string v) ? v : null, out string ok));
        Assert.AreEqual(20000, ok.Length);
    }

    /// <summary>Variable simple fallback.</summary>
    [Test]
    public void VariableSimpleFallback()
    {
        var vars = new Dictionary<string, string> { ["--c"] = "red" };
        Assert.IsTrue(VariableResolver.TryResolve("var(--c)", name => vars.TryGetValue(name, out string v) ? v : null, out string resolved));
        Assert.AreEqual("red", resolved);
        Assert.IsTrue(VariableResolver.TryResolve("var(--missing, blue)", name => vars.TryGetValue(name, out string v) ? v : null, out string fb));
        Assert.AreEqual("blue", fb);
    }

    /// <summary>A fallback can hold another variable.</summary>
    [Test]
    public void AFallbackCanHoldAnotherVariable()
    {
        Assert.IsTrue(VariableResolver.TryResolve("var(--x, var(--b))", name => name == "--b" ? "10px" : null, out string nested));
        Assert.AreEqual("10px", nested);
        Assert.IsFalse(VariableResolver.TryResolve("var(--missing)", _ => null, out _));
    }

    /// <summary>Fallbacks inside fallbacks end somewhere.</summary>
    [Test]
    public void FallbacksInsideFallbacksEndSomewhere()
    {
        string deep = string.Concat(System.Linq.Enumerable.Repeat("var(--x, ", 5000)) + "1px" + new string(')', 5000);
        Assert.IsFalse(VariableResolver.TryResolve(deep, _ => null, out _));
    }

    /// <summary>Variable inside value.</summary>
    [Test]
    public void VariableInsideValue()
    {
        var vars = new Dictionary<string, string> { ["--c"] = "#fff" };
        Assert.IsTrue(VariableResolver.TryResolve("1px solid var(--c)", name => vars.TryGetValue(name, out string v) ? v : null, out string resolved));
        Assert.AreEqual("1px solid #fff", resolved);
    }

    /// <summary>Top level split respects parens and quotes.</summary>
    [Test]
    public void TopLevelSplitRespectsParensAndQuotes()
    {
        Assert.IsTrue(TopLevelSplit.TrySplit("a, rgb(1,2,3), \"x,y\"", ',', out string[] parts));
        Assert.AreEqual(3, parts.Length);
        Assert.AreEqual("rgb(1,2,3)", parts[1]);
        Assert.IsFalse(TopLevelSplit.TrySplit("a, (b", ',', out _));
    }

    /// <summary>Seeded fuzz: never Throws - never throws and stays bounded.</summary>
    [Test]
    public void FuzzNeverThrows()
    {
        var rng = new SeededRandom(2024);
        string alphabet = "abcXYZ0123456789 -_,/\"'var()px";
        for (int i = 0; i < 200; i++)
        {
            int len = rng.Next(0, 32);
            var chars = new char[len];
            for (int j = 0; j < len; j++) chars[j] = alphabet[rng.Next(alphabet.Length)];
            string input = new string(chars);
            Assert.DoesNotThrow(() => FontFamilyParser.TryParse(input, out _));
            Assert.DoesNotThrow(() => FontWeightParser.TryParse(input, out _));
            Assert.DoesNotThrow(() => FontShorthandParser.TryParse(input, Ctx(), out _, out _, out _, out _, out _));
            Assert.DoesNotThrow(() => VariableResolver.TryResolve(input, _ => null, out _));
            Assert.DoesNotThrow(() => TopLevelSplit.TrySplit(input, ',', out _));
        }
    }

    /// <summary>Strings are not searched for variables.</summary>
    [TestCase("var(--a, \")\")", "\")\"")]
    [TestCase("var(--a, \",\") x", "\",\" x")]
    [TestCase("\"var(--b)\" var(--b)", "\"var(--b)\" 1px")]
    [TestCase("'it\\'s var(--b)'", "'it\\'s var(--b)'")]
    public void StringsAreNotSearchedForVariables(string value, string expected)
    {
        Assert.IsTrue(VariableResolver.TryResolve(value, name => name == "--b" ? "1px" : null, out string resolved));
        Assert.AreEqual(expected, resolved);
    }
}
