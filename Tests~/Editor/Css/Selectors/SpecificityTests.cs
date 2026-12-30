using NUnit.Framework;
using HtmlUi.Css;
using HtmlUi.Dom;

namespace HtmlUi.Tests.Css.Selectors;

/// <summary>Packed (a,b,c) specificity table, including functional pseudo-classes.</summary>
[TestFixture]
internal class SpecificityTests
{
    private static int Pack(int a, int b, int c) => a * 65536 + b * 256 + c;

    /// <summary>Packed specificity of a single-item selector.</summary>
    private static int Spec(string selector)
    {
        var bag = new DiagnosticBag();
        var list = SelectorParser.Parse(selector, "t.css", 1, bag);
        Assert.AreEqual(0, bag.Items.Count, "selector should parse: " + selector);
        Assert.AreEqual(1, list.Items.Count, selector);
        return list.Items[0].Specificity;
    }

    /// <summary>Many classes never reach an id.</summary>
    [Test]
    public void ManyClassesNeverReachAnId()
    {
        string classes = string.Concat(System.Linq.Enumerable.Repeat(".a", 300));
        Assert.Less(Spec(classes), Spec("#x"));
        Assert.Greater(Spec("#x" + classes), Spec("#x.a"));
    }

    /// <summary>Basic table.</summary>
    [Test]
    public void BasicTable()
    {
        Assert.AreEqual(Pack(0, 0, 0), Spec("*"));
        Assert.AreEqual(Pack(0, 0, 1), Spec("div"));
        Assert.AreEqual(Pack(0, 1, 0), Spec(".card"));
        Assert.AreEqual(Pack(1, 0, 0), Spec("#main"));
        Assert.AreEqual(Pack(0, 1, 1), Spec("div.card"));
        Assert.AreEqual(Pack(0, 2, 0), Spec(".a.b"));
        Assert.AreEqual(Pack(1, 1, 1), Spec("div#main.card"));
        Assert.AreEqual(Pack(0, 1, 0), Spec("[href]"));
        Assert.AreEqual(Pack(0, 1, 1), Spec("div[href]"));
        Assert.AreEqual(Pack(0, 1, 0), Spec(":hover"));
        Assert.AreEqual(Pack(0, 1, 1), Spec("a:hover"));
        Assert.AreEqual(Pack(0, 1, 0), Spec(":first-child"));
        Assert.AreEqual(Pack(0, 1, 0), Spec(":nth-child(2n+1)"));
    }

    /// <summary>Combinators add nothing.</summary>
    [Test]
    public void CombinatorsAddNothing()
    {
        Assert.AreEqual(Pack(0, 0, 2), Spec("div p"));
        Assert.AreEqual(Pack(0, 0, 2), Spec("div > p"));
        Assert.AreEqual(Pack(0, 0, 2), Spec("div + p"));
        Assert.AreEqual(Pack(0, 0, 2), Spec("div ~ p"));
        Assert.AreEqual(Pack(1, 1, 3), Spec("#a .b c d > e"));
    }

    /// <summary>Pseudo elements count as types.</summary>
    [Test]
    public void PseudoElementsCountAsTypes()
    {
        Assert.AreEqual(Pack(0, 0, 2), Spec("p::before"));
        Assert.AreEqual(Pack(0, 1, 2), Spec("p.card::after"));
        Assert.AreEqual(Pack(0, 0, 1), Spec("::before"));
    }

    /// <summary>Is not has take highest argument.</summary>
    [Test]
    public void IsNotHasTakeHighestArgument()
    {
        Assert.AreEqual(Pack(1, 0, 0), Spec(":is(#main, .card)"));
        Assert.AreEqual(Pack(0, 1, 0), Spec(":is(.card, div)"));
        Assert.AreEqual(Pack(1, 0, 1), Spec("div:not(#main)"));
        Assert.AreEqual(Pack(0, 1, 0), Spec(":not(.card)"));
        Assert.AreEqual(Pack(0, 1, 0), Spec(":has(.target)"));
        Assert.AreEqual(Pack(1, 0, 0), Spec(":has(#x)"));
        Assert.AreEqual(Pack(0, 1, 1), Spec("div:has(.target)"));
        Assert.AreEqual(Pack(0, 0, 1), Spec(":has(div)"));
        Assert.AreEqual(Pack(0, 0, 0), Spec(":has(*)"));
    }

    /// <summary>Where counts zero.</summary>
    [Test]
    public void WhereCountsZero()
    {
        Assert.AreEqual(Pack(0, 0, 0), Spec(":where(#main)"));
        Assert.AreEqual(Pack(0, 1, 0), Spec(".card:where(#main)"));
        Assert.AreEqual(Pack(0, 0, 1), Spec("div:where(.x.y)"));
    }

    /// <summary>Nested functional specificity.</summary>
    [Test]
    public void NestedFunctionalSpecificity()
    {
        Assert.AreEqual(Pack(1, 0, 0), Spec(":is(:not(#a))"));
        Assert.AreEqual(Pack(0, 3, 0), Spec(".row:has(.t:hover)"));
        Assert.AreEqual(Pack(1, 0, 0), Spec(":has(> #x)"));
    }

    /// <summary>List items carry own specificity.</summary>
    [Test]
    public void ListItemsCarryOwnSpecificity()
    {
        var bag = new DiagnosticBag();
        var list = SelectorParser.Parse("#a, div.b, *", "t.css", 1, bag);
        Assert.AreEqual(3, list.Items.Count);
        Assert.AreEqual(Pack(1, 0, 0), list.Items[0].Specificity);
        Assert.AreEqual(Pack(0, 1, 1), list.Items[1].Specificity);
        Assert.AreEqual(Pack(0, 0, 0), list.Items[2].Specificity);
    }

    /// <summary>Ordering holds.</summary>
    [Test]
    public void OrderingHolds()
    {
        Assert.Greater(Spec("#a"), Spec(".a.b.c"));
        Assert.Greater(Spec(".a.b"), Spec(".a"));
        Assert.Greater(Spec("div.a"), Spec(".a"));
    }
}
