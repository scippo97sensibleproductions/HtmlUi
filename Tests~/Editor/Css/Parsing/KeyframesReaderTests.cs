using System;
using System.Text;
using NUnit.Framework;
using HtmlUi.Css;
using HtmlUi.Dom;

namespace HtmlUi.Tests.Css.Parsing;

/// <summary>KeyframesReader: stable offset order, name rules and recovery.</summary>
[TestFixture]
public class KeyframesReaderTests
{
    /// <summary>Parses CSS text as test.css starting at line 1.</summary>
    private static Stylesheet Parse(string css, DiagnosticBag bag) => CssParser.Parse(css, "test.css", 1, bag);

    /// <summary>The named @keyframes rule (asserts it exists).</summary>
    private static KeyframesRule Rule(Stylesheet sheet, string name)
    {
        Assert.IsTrue(sheet.Keyframes.TryGetValue(name, out var rule), "missing @keyframes " + name);
        return rule;
    }

    /// <summary>Number of diagnostics with this code.</summary>
    private static int CountCode(DiagnosticBag bag, string code)
    {
        int count = 0;
        for (int i = 0; i < bag.Items.Count; i++)
            if (bag.Items[i].Code == code) count++;
        return count;
    }

    /// <summary>First diagnostic with this code, or null.</summary>
    private static Diagnostic Find(DiagnosticBag bag, string code)
    {
        for (int i = 0; i < bag.Items.Count; i++)
            if (bag.Items[i].Code == code) return bag.Items[i];
        return null;
    }

    /// <summary>Equal offsets keep source order after sorting.</summary>
    [Test]
    public void EqualOffsets_KeepSourceOrderAfterSorting()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("@keyframes k { 50% { a: 1; } 0% { a: 2; } 50% { a: 3; } to { a: 4; } }", bag);
        var frames = Rule(sheet, "k").Frames;
        Assert.AreEqual(4, frames.Length);
        Assert.AreEqual(0f, frames[0].Offset, 1e-6f);
        Assert.AreEqual(0.5f, frames[1].Offset, 1e-6f);
        Assert.AreEqual(0.5f, frames[2].Offset, 1e-6f);
        Assert.AreEqual(1f, frames[3].Offset, 1e-6f);
        Assert.AreEqual("2", frames[0].Declarations[0].Value);
        Assert.AreEqual("1", frames[1].Declarations[0].Value);
        Assert.AreEqual("3", frames[2].Declarations[0].Value);
        Assert.AreEqual("4", frames[3].Declarations[0].Value);
        Assert.AreEqual(0, bag.Items.Count);
    }

    /// <summary>Forty frames at one offset keep source order.</summary>
    [Test]
    public void FortyFramesAtOneOffset_KeepSourceOrder()
    {
        var css = new StringBuilder("@keyframes k {");
        for (int i = 0; i < 40; i++) css.Append($" 25% {{ a: {i}; }}");
        css.Append(" }");
        var bag = new DiagnosticBag();
        var frames = Rule(Parse(css.ToString(), bag), "k").Frames;
        Assert.AreEqual(40, frames.Length);
        for (int i = 0; i < 40; i++)
        {
            Assert.AreEqual(0.25f, frames[i].Offset, 1e-6f);
            Assert.AreEqual(i.ToString(), frames[i].Declarations[0].Value);
        }
    }

    /// <summary>Comma selector two frames share declarations.</summary>
    [Test]
    public void CommaSelector_TwoFramesShareDeclarations()
    {
        var bag = new DiagnosticBag();
        var frames = Rule(Parse("@keyframes k { from, 50% { a: 1; } }", bag), "k").Frames;
        Assert.AreEqual(2, frames.Length);
        Assert.AreEqual(0f, frames[0].Offset, 1e-6f);
        Assert.AreEqual(0.5f, frames[1].Offset, 1e-6f);
        Assert.AreEqual("1", frames[0].Declarations[0].Value);
        Assert.AreEqual("1", frames[1].Declarations[0].Value);
        Assert.AreSame(frames[0].Declarations, frames[1].Declarations);
    }

    /// <summary>Bad offsets are reported and other frames stay.</summary>
    [Test]
    public void BadOffsets_AreReportedAndOtherFramesStay()
    {
        var bag = new DiagnosticBag();
        var frames = Rule(Parse("@keyframes k { 120% { a: 1; } -1% { a: 2; } abc { a: 3; } 50% { a: 4; } }", bag), "k").Frames;
        Assert.AreEqual(1, frames.Length);
        Assert.AreEqual(0.5f, frames[0].Offset, 1e-6f);
        Assert.AreEqual("4", frames[0].Declarations[0].Value);
        Assert.AreEqual(3, CountCode(bag, "CSS001"));
    }

    /// <summary>Fractional percent is divided by hundred.</summary>
    [Test]
    public void FractionalPercent_IsDividedByHundred()
    {
        var bag = new DiagnosticBag();
        var frames = Rule(Parse("@keyframes k { 25% { a: 1; } 0.5% { a: 2; } }", bag), "k").Frames;
        Assert.AreEqual(2, frames.Length);
        Assert.AreEqual(0.005f, frames[0].Offset, 1e-6f);
        Assert.AreEqual("2", frames[0].Declarations[0].Value);
        Assert.AreEqual(0.25f, frames[1].Offset, 1e-6f);
        Assert.AreEqual("1", frames[1].Declarations[0].Value);
    }

    /// <summary>Quoted name is read verbatim.</summary>
    [Test]
    public void QuotedName_IsReadVerbatim()
    {
        var bag = new DiagnosticBag();
        var frames = Rule(Parse("@keyframes \"spin it\" { from { a: 1; } }", bag), "spin it").Frames;
        Assert.AreEqual(1, frames.Length);
        Assert.AreEqual(0f, frames[0].Offset, 1e-6f);
        Assert.AreEqual(0, bag.Items.Count);
    }

    /// <summary>Reserved names are reported and block skipped.</summary>
    [Test]
    public void ReservedNames_AreReportedAndBlockSkipped()
    {
        string[] names = ["none", "initial", "inherit", "unset", "NONE"];
        for (int i = 0; i < names.Length; i++)
        {
            var bag = new DiagnosticBag();
            var sheet = Parse($"@keyframes {names[i]} {{ from {{ a: 1; }} }} p {{ x: 1; }}", bag);
            Assert.AreEqual(0, sheet.Keyframes.Count, names[i]);
            Assert.AreEqual(1, CountCode(bag, "CSS001"), names[i]);
            var d = Find(bag, "CSS001");
            Assert.AreEqual("bad animation name", d.Message);
            Assert.AreEqual("choose another name", d.Hint);
            Assert.AreEqual(1, sheet.Rules.Count);
        }
        // The quoted form is a plain name, not the keyword.
        var bag2 = new DiagnosticBag();
        var sheet2 = Parse("@keyframes \"none\" { from { a: 1; } }", bag2);
        Assert.AreEqual(1, Rule(sheet2, "none").Frames.Length);
        Assert.AreEqual(0, bag2.Items.Count);
    }

    /// <summary>Missing closing brace is reported at opening brace.</summary>
    [Test]
    public void MissingClosingBrace_IsReportedAtOpeningBrace()
    {
        var bag = new DiagnosticBag();
        var frames = Rule(Parse("@keyframes k { 50% { a: 1; }", bag), "k").Frames;
        Assert.AreEqual(1, frames.Length);
        Assert.AreEqual(0.5f, frames[0].Offset, 1e-6f);
        var d = Find(bag, "CSS001");
        Assert.IsNotNull(d);
        Assert.AreEqual("Missing }", d.Message);
        Assert.AreEqual(1, d.Line);
        Assert.AreEqual(14, d.Column);
    }

    /// <summary>Empty block gives zero frames.</summary>
    [Test]
    public void EmptyBlock_GivesZeroFrames()
    {
        var bag = new DiagnosticBag();
        var frames = Rule(Parse("@keyframes k { }", bag), "k").Frames;
        Assert.AreEqual(0, frames.Length);
        Assert.AreEqual(0, bag.Items.Count);
    }

    /// <summary>Seeded fuzz: never Throws And Offsets Stay In Range - never throws and stays bounded.</summary>
    [Test]
    public void SeededFuzz_NeverThrowsAndOffsetsStayInRange()
    {
        string[] chunks = ["@keyframes ", "k", "{", "}", "%", "from", "to", ",", ";", "a:1",
            "\"none\"", "none", "120%", "-1%", " ", "50%", "0.5%", "\n", "''", "\\", "NaN%", "1e9%"];
        var rng = new Random(20261223);
        for (int iter = 0; iter < 400; iter++)
        {
            var css = new StringBuilder();
            int n = rng.Next(1, 40);
            for (int i = 0; i < n; i++) css.Append(chunks[rng.Next(chunks.Length)]);
            var bag = new DiagnosticBag();
            var sheet = Parse(css.ToString(), bag);
            Assert.IsNotNull(sheet);
            foreach (var rule in sheet.Keyframes.Values)
            {
                float prev = 0f;
                for (int i = 0; i < rule.Frames.Length; i++)
                {
                    float off = rule.Frames[i].Offset;
                    Assert.IsTrue(float.IsFinite(off) && off >= 0f && off <= 1f, "offset out of range: " + off);
                    Assert.IsTrue(off >= prev, "offsets not sorted");
                    prev = off;
                }
            }
        }
    }

    /// <summary>Load thousands of frames complete in stable order.</summary>
    [Test]
    public void Load_ThousandsOfFrames_CompleteInStableOrder()
    {
        var css = new StringBuilder("@keyframes big {");
        for (int i = 0; i < 2500; i++) css.Append($" 75% {{ a: {i}; }}");
        for (int i = 2500; i < 5000; i++) css.Append($" 25% {{ a: {i}; }}");
        css.Append(" }");
        var bag = new DiagnosticBag();
        var frames = Rule(Parse(css.ToString(), bag), "big").Frames;
        Assert.AreEqual(5000, frames.Length);
        for (int j = 0; j < 2500; j++)
        {
            Assert.AreEqual(0.25f, frames[j].Offset, 1e-6f);
            Assert.AreEqual((2500 + j).ToString(), frames[j].Declarations[0].Value);
        }
        for (int j = 2500; j < 5000; j++)
        {
            Assert.AreEqual(0.75f, frames[j].Offset, 1e-6f);
            Assert.AreEqual((j - 2500).ToString(), frames[j].Declarations[0].Value);
        }
    }
}
