using NUnit.Framework;
using HtmlUi.Css;
using HtmlUi.Dom;

namespace HtmlUi.Tests.Css.Selectors;

/// <summary>Selector grammar strictness: trailing text, empty items, depth and nth spacing.</summary>
[TestFixture]
public class SelectorParseTests
{
    /// <summary>Parses a selector into the given bag.</summary>
    private static SelectorList Parse(string selector, DiagnosticBag bag)
        => SelectorParser.Parse(selector, "t.css", 1, bag);

    /// <summary>True when the bag holds this diagnostic code.</summary>
    private static bool HasCode(DiagnosticBag bag, string code)
    {
        for (int i = 0; i < bag.Items.Count; i++)
            if (bag.Items[i].Code == code) return true;
        return false;
    }

    /// <summary>Asserts the selector is invalid with CSS003.</summary>
    private static void Invalid(string selector)
    {
        var bag = new DiagnosticBag();
        var list = Parse(selector, bag);
        Assert.AreEqual(0, list.Items.Count, "should be invalid: " + selector);
        Assert.IsTrue(HasCode(bag, "CSS003"), "CSS003 for: " + selector);
    }

    /// <summary>Trailing text is invalid.</summary>
    [Test]
    public void TrailingText_IsInvalid()
    {
        Invalid("div ) x");
        Invalid("div%");
        Invalid("a !b");
        Invalid("div p !important");
    }

    /// <summary>Empty list items are invalid.</summary>
    [Test]
    public void EmptyListItems_AreInvalid()
    {
        Invalid("div,");
        Invalid(",div");
        Invalid("div,,p");
        Invalid(":not()");
        Invalid(":has()");
        Invalid("div:has(p:has(a))");
        Invalid("div:has(:not(:has(a)))");
    }

    /// <summary>Bad combinators are invalid.</summary>
    [Test]
    public void BadCombinators_AreInvalid()
    {
        Invalid("a > > b");
        Invalid("a >");
        Invalid("a +");
        Invalid("> a");
    }

    /// <summary>Misplaced type or universal are invalid.</summary>
    [Test]
    public void MisplacedTypeOrUniversal_AreInvalid()
    {
        Invalid("[x]div");
        Invalid(".a*");
        Invalid("*div");
        Invalid("div*");
    }

    /// <summary>Is where may be empty and forgiving.</summary>
    [Test]
    public void IsWhereMayBeEmptyAndForgiving()
    {
        var bag = new DiagnosticBag();
        var isList = Parse(":is()", bag);
        Assert.AreEqual(1, isList.Items.Count);
        Assert.AreEqual(0, isList.Items[0].Specificity);
        var doc = HtmlParser.Parse("<html><body><div id=\"d\"></div></body></html>", "t.html", new DiagnosticBag());
        Assert.IsFalse(isList.Matches(doc.GetElementById("d")));
        var bag2 = new DiagnosticBag();
        var whereList = Parse(":where(div, %%bad)", bag2);
        Assert.AreEqual(1, whereList.Items.Count);
        Assert.IsTrue(HasCode(bag2, "CSS003"));
        Assert.IsTrue(whereList.Matches(doc.GetElementById("d")));
    }

    /// <summary>Deep nesting does not crash.</summary>
    [Test]
    public void DeepNesting_DoesNotCrash()
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < 20000; i++) sb.Append(":not(");
        sb.Append("div");
        for (int i = 0; i < 20000; i++) sb.Append(')');
        var bag = new DiagnosticBag();
        var list = Parse(sb.ToString(), bag);
        Assert.AreEqual(0, list.Items.Count);
        Assert.IsTrue(HasCode(bag, "CSS003"));
    }

    /// <summary>Many compounds are limited.</summary>
    [Test]
    public void ManyCompounds_AreLimited()
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < 300; i++) { if (i > 0) sb.Append(' '); sb.Append("div"); }
        var bag = new DiagnosticBag();
        var list = Parse(sb.ToString(), bag);
        Assert.AreEqual(0, list.Items.Count);
    }

    /// <summary>Nth spacing rules.</summary>
    [Test]
    public void NthSpacingRules()
    {
        var bag = new DiagnosticBag();
        Assert.AreEqual(1, Parse(":nth-child(2n + 1)", bag).Items.Count);
        Assert.AreEqual(1, Parse(":nth-child(2n+1)", bag).Items.Count);
        Assert.AreEqual(1, Parse(":nth-child(2n - 1)", bag).Items.Count);
        Invalid(":nth-child(2 n+1)");
        Invalid(":nth-child(- n)");
        Assert.AreEqual(1, Parse(":nth-child(2n +1)", bag).Items.Count);
        Assert.AreEqual(1, Parse(":nth-child(2n+ 1)", bag).Items.Count);
        Assert.AreEqual(1, Parse(":nth-child(-n+3)", bag).Items.Count);
        Invalid(":nth-child(+ 2n)");
        Invalid(":nth-child(2n 1)");
        Invalid(":nth-child(2n + -1)");
        Invalid(":nth-child(99999999999)");
        Invalid("[x=5]");
    }

    /// <summary>Column position uses start column.</summary>
    [Test]
    public void ColumnPosition_UsesStartColumn()
    {
        var bag2 = new DiagnosticBag();
        CssParser.Parse("p { x: 1; } :hober { y: 2; }", "t.css", 1, bag2);
        Diagnostic d = null;
        foreach (var item in bag2.Items) if (item.Code == "CSS003") d = item;
        Assert.IsNotNull(d);
        Assert.AreEqual(1, d.Line);
        Assert.Greater(d.Column, 10);
    }

    /// <summary>Comment lines shift selector line.</summary>
    [Test]
    public void CommentLines_ShiftSelectorLine()
    {
        var bag = new DiagnosticBag();
        CssParser.Parse("/* one\ntwo */ :hober { x: 1; }", "t.css", 1, bag);
        Diagnostic d = null;
        foreach (var item in bag.Items) if (item.Code == "CSS003") d = item;
        Assert.IsNotNull(d);
        Assert.AreEqual(2, d.Line);
    }
}
