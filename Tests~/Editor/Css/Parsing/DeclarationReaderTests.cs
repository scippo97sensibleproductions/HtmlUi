using System;
using System.Text;
using NUnit.Framework;
using HtmlUi.Css;
using HtmlUi.Dom;

namespace HtmlUi.Tests.Css.Parsing;

/// <summary>Declaration reading: missing-; recovery, comments, !important and bracket errors.</summary>
[TestFixture]
internal class DeclarationReaderTests
{
/// <summary>String left open after the recovery point keeps the first declaration.</summary>
[Test]
public void StringLeftOpenAfterTheRecoveryPointKeepsTheFirstDeclaration()
{
    var bag = new DiagnosticBag();
    var sheet = CssParser.Parse("p{ color: red\n content: \"abc\n}", "t.css", 1, bag);
    Assert.AreEqual(1, sheet.Rules[0].Declarations.Count);
    Assert.AreEqual("red", sheet.Rules[0].Declarations[0].Value);
}

    /// <summary>Parses CSS text as t.css starting at line 1.</summary>
    private static Stylesheet Parse(string css, DiagnosticBag bag)
    {
        return CssParser.Parse(css, "t.css", 1, bag);
    }

    /// <summary>First diagnostic whose message contains the text.</summary>
    private static Diagnostic Find(DiagnosticBag bag, string messagePart)
    {
        for (int i = 0; i < bag.Items.Count; i++)
            if (bag.Items[i].Message.Contains(messagePart, StringComparison.Ordinal)) return bag.Items[i];
        return null;
    }

    /// <summary>Missing semicolon multi line value with comment recovers both declarations.</summary>
    [Test]
    public void MissingSemicolonMultiLineValueWithCommentRecoversBothDeclarations()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("p{\n transition: a 1s,\n   b 2s /* x: y */\n color: red;\n}", bag);
        Assert.AreEqual(1, sheet.Rules.Count);
        var decls = sheet.Rules[0].Declarations;
        Assert.AreEqual(2, decls.Count);
        Assert.AreEqual("transition", decls[0].Property);
        Assert.AreEqual("a 1s,\n   b 2s", decls[0].Value);
        Assert.IsFalse(decls[0].Important);
        Assert.AreEqual(2, decls[0].Line);
        Assert.AreEqual(2, decls[0].Column);
        Assert.AreEqual("color", decls[1].Property);
        Assert.AreEqual("red", decls[1].Value);
        Assert.AreEqual(4, decls[1].Line);
        Assert.AreEqual(2, decls[1].Column);
        var d = Find(bag, "Missing ;");
        Assert.IsNotNull(d);
        Assert.AreEqual("CSS001", d.Code);
        Assert.AreEqual(2, d.Line);
        Assert.AreEqual(2, d.Column);
        StringAssert.Contains("transition", d.Message);
    }

    /// <summary>Missing semicolon comment with colon before value colon in comment is skipped.</summary>
    [Test]
    public void MissingSemicolonCommentWithColonBeforeValueColonInCommentIsSkipped()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("p{ transition: /* x: y */ a 1s,\n b 2s\n color: red; }", bag);
        var decls = sheet.Rules[0].Declarations;
        Assert.AreEqual(2, decls.Count);
        Assert.AreEqual("a 1s,\n b 2s", decls[0].Value);
        Assert.AreEqual("red", decls[1].Value);
        Assert.AreEqual(3, decls[1].Line);
        Assert.AreEqual(2, decls[1].Column);
        Assert.IsNotNull(Find(bag, "Missing ;"));
    }

    /// <summary>Missing semicolon on same line drops declaration keeps next.</summary>
    [Test]
    public void MissingSemicolonOnSameLineDropsDeclarationKeepsNext()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("p{ a: b c: d; e: f }", bag);
        var decls = sheet.Rules[0].Declarations;
        Assert.AreEqual(1, decls.Count);
        Assert.AreEqual("e", decls[0].Property);
        Assert.AreEqual("f", decls[0].Value);
        var d = Find(bag, "Missing ;");
        Assert.IsNotNull(d);
        // a starts at column 4: the error must point there, not at the stray colon.
        Assert.AreEqual(1, d.Line);
        Assert.AreEqual(4, d.Column);
    }

    /// <summary>Missing semicolon break only inside comment drops declaration.</summary>
    [Test]
    public void MissingSemicolonBreakOnlyInsideCommentDropsDeclaration()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("p{ a: b /* x\n y: z */ c: d; e: f }", bag);
        var decls = sheet.Rules[0].Declarations;
        Assert.AreEqual(1, decls.Count);
        Assert.AreEqual("e", decls[0].Property);
        Assert.IsNotNull(Find(bag, "Missing ;"));
    }

    /// <summary>Custom property colon in value is kept.</summary>
    [Test]
    public void CustomPropertyColonInValueIsKept()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("p{ --x: a:b; }", bag);
        Assert.AreEqual(1, sheet.Rules[0].Declarations.Count);
        Assert.AreEqual("--x", sheet.Rules[0].Declarations[0].Property);
        Assert.AreEqual("a:b", sheet.Rules[0].Declarations[0].Value);
        Assert.AreEqual(0, bag.Items.Count);
    }

    /// <summary>Data URL colon and semicolon inside parens no report.</summary>
    [Test]
    public void DataUrlColonAndSemicolonInsideParensNoReport()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("p{ background: url(data:image/png;base64,AA==); }", bag);
        Assert.AreEqual(1, sheet.Rules[0].Declarations.Count);
        Assert.AreEqual("url(data:image/png;base64,AA==)", sheet.Rules[0].Declarations[0].Value);
        Assert.AreEqual(0, bag.Items.Count);
    }

    /// <summary>Important comment between bang and word.</summary>
    [Test]
    public void ImportantCommentBetweenBangAndWord()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("p{ color: red ! /* why */ important; }", bag);
        Assert.AreEqual(1, sheet.Rules[0].Declarations.Count);
        Assert.IsTrue(sheet.Rules[0].Declarations[0].Important);
        Assert.AreEqual("red", sheet.Rules[0].Declarations[0].Value);
    }

    /// <summary>Important line break between bang and word.</summary>
    [Test]
    public void ImportantLineBreakBetweenBangAndWord()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("p{ color: red !\n important; }", bag);
        Assert.AreEqual(1, sheet.Rules[0].Declarations.Count);
        Assert.IsTrue(sheet.Rules[0].Declarations[0].Important);
        Assert.AreEqual("red", sheet.Rules[0].Declarations[0].Value);
    }

    /// <summary>String containing important is not important.</summary>
    [Test]
    public void StringContainingImportantIsNotImportant()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("p{ content: \"!important\"; }", bag);
        Assert.AreEqual(1, sheet.Rules[0].Declarations.Count);
        Assert.IsFalse(sheet.Rules[0].Declarations[0].Important);
        Assert.AreEqual("\"!important\"", sheet.Rules[0].Declarations[0].Value);
    }

    /// <summary>Missing close paren reported at the bracket.</summary>
    [Test]
    public void MissingCloseParenReportedAtTheBracket()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("p{ color: rgb(1, 2", bag);
        var d = Find(bag, "Missing )");
        Assert.IsNotNull(d);
        Assert.AreEqual(1, d.Line);
        Assert.AreEqual(14, d.Column);
        Assert.AreEqual("rgb(1, 2", sheet.Rules[0].Declarations[0].Value);
    }

    /// <summary>Missing close bracket reported at the bracket.</summary>
    [Test]
    public void MissingCloseBracketReportedAtTheBracket()
    {
        var bag = new DiagnosticBag();
        Parse("p{ x: a[1, 2", bag);
        var d = Find(bag, "Missing ]");
        Assert.IsNotNull(d);
        Assert.AreEqual(1, d.Line);
        Assert.AreEqual(8, d.Column);
    }

    /// <summary>Unterminated string reported at the quote declaration dropped.</summary>
    [Test]
    public void UnterminatedStringReportedAtTheQuoteDeclarationDropped()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("p{ content: \"abc\n color: red; }", bag);
        var d = Find(bag, "unterminated string");
        Assert.IsNotNull(d);
        Assert.AreEqual(1, d.Line);
        Assert.AreEqual(13, d.Column);
        var decls = sheet.Rules[0].Declarations;
        Assert.AreEqual(1, decls.Count);
        Assert.AreEqual("color", decls[0].Property);
        Assert.AreEqual("red", decls[0].Value);
        Assert.AreEqual(2, decls[0].Line);
        Assert.AreEqual(2, decls[0].Column);
    }

    /// <summary>Seeded fuzz: random Garbage Never Throws - never throws and stays bounded.</summary>
    [Test]
    public void FuzzRandomGarbageNeverThrows()
    {
        const string alphabet = "{}();:/*\"'\n abc!-\\";
        var rng = new SeededRandom(20261223);
        for (int i = 0; i < 200; i++)
        {
            var sb = new StringBuilder(200);
            for (int j = 0; j < 200; j++) sb.Append(alphabet[rng.Next(alphabet.Length)]);
            var bag = new DiagnosticBag();
            Assert.IsNotNull(CssParser.Parse(sb.ToString(), "fuzz.css", 1, bag));
        }
    }

    /// <summary>Load thousands of declarations.</summary>
    [Test]
    public void LoadThousandsOfDeclarations()
    {
        var sb = new StringBuilder("p{");
        for (int i = 0; i < 5000; i++) sb.Append(" x").Append(i).Append(": ").Append(i).Append(';');
        sb.Append(" }");
        var bag = new DiagnosticBag();
        var sheet = Parse(sb.ToString(), bag);
        var decls = sheet.Rules[0].Declarations;
        Assert.AreEqual(5000, decls.Count);
        Assert.AreEqual("x4999", decls[4999].Property);
        Assert.AreEqual("4999", decls[4999].Value);
    }
}
