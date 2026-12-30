using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HtmlUi.Css;
using HtmlUi.Dom;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Cascade;

/// <summary>Cascade lookup: buckets, ordering and the sibling/has dependency flags.</summary>
internal sealed class RuleIndexTests
{
    private static readonly int[] ExpectedEachBucketKindFindsItsRules = new[] { 0, 1, 256, 65536 };
    private static readonly int[] ExpectedSpecificityOrdersAscending = new[] { 0, 1, 4, 2, 3 };
    private static readonly int[] ExpectedOrderAcrossTwoSheets = new[] { 1, 3, 0, 2 };
    /// <summary>Compiler stand-in: empty blocks, declarations are irrelevant here.</summary>
    private static readonly Func<StyleRule, DeclarationBlock> Compile = declarations =>
        new DeclarationBlock(Array.Empty<CompiledDeclaration>(), Array.Empty<CustomProperty>());

    /// <summary>Parses a body fragment into a document.</summary>
    private static Document Doc(string innerHtml)
    {
        var bag = new DiagnosticBag();
        return HtmlParser.Parse("<html><head></head><body>" + innerHtml + "</body></html>", "t.html", bag);
    }

    /// <summary>Parses CSS text into a stylesheet.</summary>
    private static Stylesheet Sheet(string css)
    {
        var bag = new DiagnosticBag();
        var sheet = CssParser.Parse(css, "t.css", 1, bag);
        return sheet;
    }

    /// <summary>Indexes one sheet at a fixed 800×600 environment.</summary>
    private static RuleIndex IndexOf(Stylesheet sheet, bool userAgent = false)
    {
        var index = new RuleIndex();
        index.Add(sheet, userAgent, new MediaEnvironment(800, 600), Compile);
        return index;
    }

    /// <summary>Id, class, tag and catch-all buckets each find their rules, weakest first.</summary>
    [Test]
    public void EachBucketKindFindsItsRules()
    {
        var doc = Doc("<div id=\"main\" class=\"card big\">x</div><span id=\"other\">y</span>");
        var css = "#main { flex-grow: 1; } .card { flex-grow: 2; } div { flex-grow: 3; } * { flex-grow: 4; }";
        var sheet = Sheet(css);
        var index = IndexOf(sheet);
        var result = new List<MatchedBlock>();
        var div = doc.GetElementById("main");
        index.Collect(div, PseudoElement.None, null, result);
        Assert.AreEqual(4, result.Count);
        // Hand-computed specificity: #main=1*65536, .card=256, div=1, *=0.
        Assert.AreEqual(ExpectedEachBucketKindFindsItsRules, Specificities(result));
        var other = doc.GetElementById("other");
        result.Clear();
        index.Collect(other, PseudoElement.None, null, result);
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(0, result[0].Specificity);
    }

    /// <summary>Collected blocks are ordered by specificity ascending.</summary>
    [Test]
    public void SpecificityOrdersAscending()
    {
        var doc = Doc("<p id=\"p\" class=\"a b\">x</p>");
        var css = "p { order: 1; } .a { order: 2; } .a.b { order: 3; } #p { order: 4; } p.a { order: 5; }";
        var index = IndexOf(Sheet(css));
        var result = new List<MatchedBlock>();
        index.Collect(doc.GetElementById("p"), PseudoElement.None, null, result);
        Assert.AreEqual(5, result.Count);
        // Hand-computed: p(1)=0, .a(256)=1, p.a(257)=4, .a.b(512)=2, #p(65536)=3.
        Assert.AreEqual(ExpectedSpecificityOrdersAscending, Orders(result));
    }

    /// <summary>Source order runs across sheets, specificity first within each.</summary>
    [Test]
    public void OrderAcrossTwoSheets()
    {
        var doc = Doc("<div id=\"d\" class=\"x\">x</div>");
        var sheet1 = Sheet(".x { flex-grow: 1; } div { flex-grow: 2; }");
        var sheet2 = Sheet(".x { flex-grow: 3; } div { flex-grow: 4; }");
        var index = new RuleIndex();
        index.Add(sheet1, false, new MediaEnvironment(800, 600), Compile);
        index.Add(sheet2, false, new MediaEnvironment(800, 600), Compile);
        var result = new List<MatchedBlock>();
        index.Collect(doc.GetElementById("d"), PseudoElement.None, null, result);
        Assert.AreEqual(ExpectedOrderAcrossTwoSheets, Orders(result));
    }

    /// <summary>User-agent origin sorts before author even at higher specificity.</summary>
    [Test]
    public void UserAgentBeforeAuthorEvenWithHigherSpecificity()
    {
        var doc = Doc("<div id=\"d\" class=\"x\">x</div>");
        var ua = Sheet("#d { flex-grow: 1; }");
        var author = Sheet(".x { flex-grow: 2; }");
        var index = new RuleIndex();
        index.Add(ua, true, new MediaEnvironment(800, 600), Compile);
        index.Add(author, false, new MediaEnvironment(800, 600), Compile);
        var result = new List<MatchedBlock>();
        index.Collect(doc.GetElementById("d"), PseudoElement.None, null, result);
        Assert.AreEqual(2, result.Count);
        Assert.IsTrue(result[0].IsUserAgent);
        Assert.IsFalse(result[1].IsUserAgent);
        Assert.AreEqual(65536, result[0].Specificity);
        Assert.AreEqual(256, result[1].Specificity);
    }

    /// <summary>Media rules are indexed only when their condition holds.</summary>
    [Test]
    public void MediaOnAndOff()
    {
        var doc = Doc("<div id=\"d\">x</div>");
        var css = "@media (min-width: 600px) { div { flex-direction: row; } } @media (min-width: 1000px) { div { flex-direction: column; } }";
        var sheet = Sheet(css);
        var el = doc.GetElementById("d");

        var narrow = new RuleIndex();
        narrow.Add(sheet, false, new MediaEnvironment(800, 600), Compile);
        var result = new List<MatchedBlock>();
        narrow.Collect(el, PseudoElement.None, null, result);
        Assert.AreEqual(1, result.Count);

        var wide = new RuleIndex();
        wide.Add(sheet, false, new MediaEnvironment(1200, 600), Compile);
        result.Clear();
        wide.Collect(el, PseudoElement.None, null, result);
        Assert.AreEqual(2, result.Count);

        var tiny = new RuleIndex();
        tiny.Add(sheet, false, new MediaEnvironment(100, 600), Compile);
        result.Clear();
        tiny.Collect(el, PseudoElement.None, null, result);
        Assert.AreEqual(0, result.Count);
    }

    /// <summary>Main, ::before and ::after rules collect separately.</summary>
    [Test]
    public void PseudoElementsAreSeparate()
    {
        var doc = Doc("<p id=\"p\">x</p>");
        var css = "p { flex-grow: 1; } p::before { flex-grow: 2; } p::after { flex-grow: 3; }";
        var index = IndexOf(Sheet(css));
        var el = doc.GetElementById("p");
        var result = new List<MatchedBlock>();

        index.Collect(el, PseudoElement.None, null, result);
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(0, result[0].Order);

        result.Clear();
        index.Collect(el, PseudoElement.Before, null, result);
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(1, result[0].Order);

        result.Clear();
        index.Collect(el, PseudoElement.After, null, result);
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(2, result[0].Order);
    }

    /// <summary>A rule matching via two selectors appears once, at the stronger specificity.</summary>
    [Test]
    public void RuleWithTwoMatchingSelectorsAppearsOnceWithMaxSpecificity()
    {
        var doc = Doc("<a id=\"x\" class=\"x\" href=\"h\">t</a>");
        var css = "a, .x { flex-grow: 1; }";
        var index = IndexOf(Sheet(css));
        var result = new List<MatchedBlock>();
        index.Collect(doc.GetElementById("x"), PseudoElement.None, null, result);
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(256, result[0].Specificity);
    }

    /// <summary>:is(.x) is not bucketed by .x; it falls to the catch-all and still matches correctly.</summary>
    [Test]
    public void IsClassDoesNotBucketUnderClass()
    {
        var doc = Doc("<div id=\"a\" class=\"x\">a</div><span id=\"b\">b</span>");
        var css = ":is(.x) { flex-grow: 1; }";
        var index = IndexOf(Sheet(css));
        var result = new List<MatchedBlock>();
        index.Collect(doc.GetElementById("a"), PseudoElement.None, null, result);
        Assert.AreEqual(1, result.Count);
        result.Clear();
        index.Collect(doc.GetElementById("b"), PseudoElement.None, null, result);
        Assert.AreEqual(0, result.Count);
    }

    /// <summary>Adjacent (+) and general (~) sibling rules match through the index.</summary>
    [Test]
    public void SiblingSelectorsMatchThroughIndex()
    {
        var doc = Doc("<div><h2 id=\"h\">t</h2><p id=\"p1\">a</p><span id=\"mid\"></span><p id=\"p2\">b</p></div>");
        var css = "h2 + p { flex-grow: 1; } h2 ~ p { flex-grow: 2; }";
        var index = IndexOf(Sheet(css));
        var result = new List<MatchedBlock>();

        index.Collect(doc.GetElementById("p1"), PseudoElement.None, null, result);
        Assert.AreEqual(2, result.Count);

        result.Clear();
        index.Collect(doc.GetElementById("p2"), PseudoElement.None, null, result);
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(1, result[0].Order);

        result.Clear();
        index.Collect(doc.GetElementById("h"), PseudoElement.None, null, result);
        Assert.AreEqual(0, result.Count);
    }

    /// <summary>Seeded random sheets: index results equal a naive scan of every rule.</summary>
    [Test]
    public void SeededRandomComparison()
    {
        var rng = new SeededRandom(12345);
        var tags = new[] { "div", "span", "p", "a" };
        var classes = new[] { "a", "b", "c" };
        var ids = new[] { "x", "y", "z" };

        var html = new StringBuilder("<html><head></head><body>");
        var elements = new List<Element>();
        for (int i = 0; i < 200; i++)
        {
            string tag = tags[rng.Next(tags.Length)];
            string cls = rng.Next(2) == 0 ? classes[rng.Next(classes.Length)] : "";
            string id = rng.Next(2) == 0 ? ids[rng.Next(ids.Length)] : "e" + i;
            string classAttr = cls.Length > 0 ? $" class=\"{cls}\"" : "";
            html.Append(CultureInfo.InvariantCulture, $"<{tag} id=\"{id}\"{classAttr}>x</{tag}>");
        }
        html.Append("</body></html>");
        var bag = new DiagnosticBag();
        var doc = HtmlParser.Parse(html.ToString(), "t.html", bag);
        foreach (var el in doc.QuerySelectorAll("*")) elements.Add(el);

        var selectors = new string[200];
        for (int i = 0; i < 200; i++)
        {
            int kind = rng.Next(5);
            string tag = tags[rng.Next(tags.Length)];
            string cls = classes[rng.Next(classes.Length)];
            string id = ids[rng.Next(ids.Length)];
            selectors[i] = kind switch
            {
                0 => tag,
                1 => "." + cls,
                2 => "#" + id,
                3 => tag + "." + cls,
                _ => "*",
            };
        }

        var cssBuilder = new StringBuilder();
        for (int i = 0; i < 200; i++) cssBuilder.Append(selectors[i]).Append(" { flex-grow: 1; }");
        var sheet = Sheet(cssBuilder.ToString());
        Assert.AreEqual(200, sheet.Rules.Count);

        var index = IndexOf(sheet);
        var result = new List<MatchedBlock>();
        var expected = new Dictionary<int, List<int>>();
        for (int ei = 0; ei < elements.Count; ei++)
        {
            var el = elements[ei];
            index.Collect(el, PseudoElement.None, null, result);
            var orders = new List<int>();
            foreach (var block in result) orders.Add(block.Order);
            expected[ei] = orders;
        }

        for (int ei = 0; ei < elements.Count; ei++)
        {
            var el = elements[ei];
            var naiveOrders = new List<int>();
            for (int ri = 0; ri < sheet.Rules.Count; ri++)
            {
                var rule = sheet.Rules[ri];
                if (rule.Selectors.Matches(el)) naiveOrders.Add(ri);
            }
            var got = expected[ei];
            got.Sort();
            naiveOrders.Sort();
            Assert.AreEqual(naiveOrders.Count, got.Count, $"element {ei}");
            for (int k = 0; k < got.Count; k++) Assert.AreEqual(naiveOrders[k], got[k], $"element {ei} entry {k}");
        }
    }

    /// <summary>Seeded random selector fragments collect without throwing.</summary>
    [Test]
    public void SeededFuzzCompletes()
    {
        var rng = new SeededRandom(999);
        var doc = Doc("<div id=\"root\"><span class=\"a\">x</span><p class=\"b\">y</p><a href=\"h\">z</a></div>");
        var elements = new List<Element>();
        foreach (var el in doc.QuerySelectorAll("*")) elements.Add(el);
        var fragments = new[]
        {
            "div", ".a", "#root", "*", ":is(.a, span)", ":not(.a)", ":has(.a)", "div > span",
            "span + p", "span ~ a", ":first-child", ":nth-child(2n+1)", "[href]", "p.a::before",
        };
        for (int trial = 0; trial < 200; trial++)
        {
            var cssBuilder = new StringBuilder();
            int ruleCount = rng.Next(1, 20);
            for (int r = 0; r < ruleCount; r++)
            {
                cssBuilder.Append(fragments[rng.Next(fragments.Length)]);
                if (rng.Next(3) == 0) cssBuilder.Append(", ").Append(fragments[rng.Next(fragments.Length)]);
                cssBuilder.Append(" { flex-grow: 1; }");
            }
            var sheet = Sheet(cssBuilder.ToString());
            var index = new RuleIndex();
            index.Add(sheet, false, new MediaEnvironment(800, 600), Compile);
            var result = new List<MatchedBlock>();
            for (int i = 0; i < elements.Count; i++)
            {
                index.Collect(elements[i], PseudoElement.None, null, result);
                for (int j = 0; j < result.Count; j++)
                {
                    Assert.IsTrue(result[j].Order >= 0);
                    Assert.IsTrue(result[j].Specificity >= 0);
                }
            }
        }
    }

    /// <summary>Two thousand elements × two thousand class rules collect exactly.</summary>
    [Test]
    public void LoadThousands()
    {
        var html = new StringBuilder("<html><head></head><body>");
        for (int i = 0; i < 2000; i++) html.Append(CultureInfo.InvariantCulture, $"<div id=\"e{i}\" class=\"c{i % 10}\">x</div>");
        html.Append("</body></html>");
        var bag = new DiagnosticBag();
        var doc = HtmlParser.Parse(html.ToString(), "t.html", bag);
        var css = new StringBuilder();
        for (int i = 0; i < 2000; i++) css.Append(CultureInfo.InvariantCulture, $".c{i % 20} {{ flex-grow: 1; }}");
        var sheet = Sheet(css.ToString());
        var index = IndexOf(sheet);
        var result = new List<MatchedBlock>();
        int total = 0;
        foreach (var el in doc.QuerySelectorAll("div"))
        {
            index.Collect(el, PseudoElement.None, null, result);
            total += result.Count;
        }
        Assert.AreEqual(2000 * 100, total);
    }

    /// <summary>Source orders of collected blocks.</summary>
    private static int[] Orders(List<MatchedBlock> blocks)
    {
        var orders = new int[blocks.Count];
        for (int i = 0; i < blocks.Count; i++) orders[i] = blocks[i].Order;
        return orders;
    }

    /// <summary>Packed specificities of collected blocks.</summary>
    private static int[] Specificities(List<MatchedBlock> blocks)
    {
        var specs = new int[blocks.Count];
        for (int i = 0; i < blocks.Count; i++) specs[i] = blocks[i].Specificity;
        return specs;
    }
}
