using System;
using System.Collections.Generic;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Dom;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Cascade;

/// <summary>The built-in stylesheet parses clean and covers every tag in section 6.</summary>
public sealed class UserAgentStylesheetTests
{
    private const int MaxRules = 128;

    private static readonly string[] DisplayNoneTags = ["head", "title", "meta", "link", "style", "script", "template"];
    private static readonly string[] BlockTags =
    [
        "html", "body", "div", "p", "h1", "h2", "h3", "h4", "h5", "h6", "ul", "ol",
        "section", "header", "footer", "main", "nav", "article", "aside", "hr", "dialog", "li",
    ];

    /// <summary>Parses the built-in user-agent stylesheet text.</summary>
    private static Stylesheet ParseUa(DiagnosticBag bag) => CssParser.Parse(UserAgentStylesheet.Text, "ua.css", 1, bag);

    /// <summary>Document whose body holds one empty element per tag.</summary>
    private static Document DocWith(params string[] tags)
    {
        var bag = new DiagnosticBag();
        string html = "<html><body>" + string.Concat(tags.Select(t => "<" + t + "></" + t + ">")) + "</body></html>";
        return HtmlParser.Parse(html, "t.html", bag);
    }

    /// <summary>First element with a tag in document order.</summary>
    private static Element FindByTag(Document doc, string tag)
    {
        return doc.AllElements().First(e => e.TagName == tag);
    }

    /// <summary>True when any rule matching the element declares this display value.</summary>
    private static bool HasDisplayDeclaration(Stylesheet sheet, Element element, string value)
    {
        foreach (StyleRule rule in sheet.Rules)
        {
            bool declares = rule.Declarations.Any(d =>
                string.Equals(d.Property, "display", StringComparison.Ordinal) &&
                string.Equals(d.Value.Trim(), value, StringComparison.Ordinal));
            if (declares && rule.Selectors.Matches(element)) return true;
        }
        return false;
    }

    /// <summary>Winning declaration of a property (last match in source order).</summary>
    private static Declaration FindDeclaration(Stylesheet sheet, Element element, string property)
    {
        // The last matching rule in source order wins, as in the cascade for equal specificity.
        Declaration found = null;
        foreach (StyleRule rule in sheet.Rules)
        {
            if (!rule.Selectors.Matches(element)) continue;
            foreach (Declaration d in rule.Declarations)
                if (string.Equals(d.Property, property, StringComparison.Ordinal)) found = d;
        }
        return found;
    }

    /// <summary>The built-in sheet parses clean with a sane rule count.</summary>
    [Test]
    public void Text_ParsesWithZeroDiagnostics()
    {
        var bag = new DiagnosticBag();
        var sheet = ParseUa(bag);
        Assert.That(bag.Items, Is.Empty, string.Join(" | ", bag.Items.Select(d => d.ToString())));
        Assert.That(sheet.Rules.Count, Is.LessThanOrEqualTo(MaxRules));
        Assert.That(sheet.Rules.Count, Is.GreaterThan(0));
    }

    /// <summary>Only plain style rules: no keyframes, font-faces or media.</summary>
    [Test]
    public void Stylesheet_ContainsOnlyStyleRules()
    {
        var bag = new DiagnosticBag();
        var sheet = ParseUa(bag);
        Assert.That(sheet.Keyframes, Is.Empty);
        Assert.That(sheet.FontFaces, Is.Empty);
        foreach (StyleRule rule in sheet.Rules)
            Assert.That(rule.Media, Is.Null);
    }

    /// <summary>head/title/meta/link/style/script/template are display:none.</summary>
    [TestCaseSource(nameof(DisplayNoneTags))]
    public void HiddenTags_MatchDisplayNone(string tag)
    {
        var bag = new DiagnosticBag();
        var sheet = ParseUa(bag);
        Element el = FindByTag(DocWith(tag), tag);
        Assert.That(HasDisplayDeclaration(sheet, el, "none"), Is.True, tag);
    }

    /// <summary>Container tags are display:block.</summary>
    [TestCaseSource(nameof(BlockTags))]
    public void BlockTags_MatchDisplayBlock(string tag)
    {
        var bag = new DiagnosticBag();
        var sheet = ParseUa(bag);
        Element el = FindByTag(DocWith(tag), tag);
        Assert.That(HasDisplayDeclaration(sheet, el, "block"), Is.True, tag);
    }

    /// <summary>[hidden] is display:none.</summary>
    [Test]
    public void HiddenDiv_MatchesDisplayNone()
    {
        var bag = new DiagnosticBag();
        var sheet = ParseUa(bag);
        var doc = new DiagnosticBag();
        Document document = HtmlParser.Parse("<html><body><div hidden></div></body></html>", "t.html", doc);
        Element div = FindByTag(document, "div");
        Assert.That(HasDisplayDeclaration(sheet, div, "none"), Is.True);
    }

    /// <summary>A closed dialog is display:none; an open one is positioned absolute.</summary>
    [Test]
    public void ClosedDialog_MatchesDisplayNone_OpenOneDoesNot()
    {
        var bag = new DiagnosticBag();
        var sheet = ParseUa(bag);
        var docBag = new DiagnosticBag();
        Document closed = HtmlParser.Parse("<html><body><dialog></dialog></body></html>", "t.html", docBag);
        Element closedDialog = FindByTag(closed, "dialog");
        Assert.That(HasDisplayDeclaration(sheet, closedDialog, "none"), Is.True);

        Document open = HtmlParser.Parse("<html><body><dialog open></dialog></body></html>", "t.html", new DiagnosticBag());
        Element openDialog = FindByTag(open, "dialog");
        Assert.That(HasDisplayDeclaration(sheet, openDialog, "none"), Is.False);
        Assert.That(FindDeclaration(sheet, openDialog, "position")?.Value.Trim(), Is.EqualTo("absolute"));
    }

    /// <summary>h1–h6 step down in em sizes, all bold.</summary>
    [Test]
    public void HeadingSizes_StepDownFromH1ToH6()
    {
        var bag = new DiagnosticBag();
        var sheet = ParseUa(bag);
        string[] expectedEm = ["2em", "1.5em", "1.17em", "1em", "0.83em", "0.67em"];
        for (int level = 0; level < 6; level++)
        {
            string tag = "h" + (level + 1);
            Element el = FindByTag(DocWith(tag), tag);
            Assert.That(FindDeclaration(sheet, el, "font-size")?.Value.Trim(), Is.EqualTo(expectedEm[level]), tag);
            Assert.That(FindDeclaration(sheet, el, "font-weight")?.Value.Trim(), Is.EqualTo("bold"), tag);
        }
    }

    /// <summary>body margin 8px, paragraph margin 1em 0.</summary>
    [Test]
    public void BodyAndParagraph_Margins()
    {
        var bag = new DiagnosticBag();
        var sheet = ParseUa(bag);
        Document doc = DocWith("p");
        Assert.That(FindDeclaration(sheet, doc.Body, "margin")?.Value.Trim(), Is.EqualTo("8px"));
        Assert.That(FindDeclaration(sheet, FindByTag(doc, "p"), "margin")?.Value.Trim(), Is.EqualTo("1em 0"));
    }

    /// <summary>b/strong bold, em/i italic, u underline, s line-through, small 0.8333em.</summary>
    [Test]
    public void InlineDecorations()
    {
        var bag = new DiagnosticBag();
        var sheet = ParseUa(bag);
        Document doc = DocWith("b", "strong", "em", "i", "u", "s", "small");
        Assert.That(FindDeclaration(sheet, FindByTag(doc, "b"), "font-weight")?.Value.Trim(), Is.EqualTo("bold"));
        Assert.That(FindDeclaration(sheet, FindByTag(doc, "strong"), "font-weight")?.Value.Trim(), Is.EqualTo("bold"));
        Assert.That(FindDeclaration(sheet, FindByTag(doc, "em"), "font-style")?.Value.Trim(), Is.EqualTo("italic"));
        Assert.That(FindDeclaration(sheet, FindByTag(doc, "i"), "font-style")?.Value.Trim(), Is.EqualTo("italic"));
        Assert.That(FindDeclaration(sheet, FindByTag(doc, "u"), "text-decoration-line")?.Value.Trim(), Is.EqualTo("underline"));
        Assert.That(FindDeclaration(sheet, FindByTag(doc, "s"), "text-decoration-line")?.Value.Trim(), Is.EqualTo("line-through"));
        Assert.That(FindDeclaration(sheet, FindByTag(doc, "small"), "font-size")?.Value.Trim(), Is.EqualTo("0.8333em"));
    }

    /// <summary>a[href] is blue, underlined, pointer; a without href is unstyled.</summary>
    [Test]
    public void AnchorWithHref_IsBlueUnderlinedAndPointable_AWithoutHrefIsNot()
    {
        var bag = new DiagnosticBag();
        var sheet = ParseUa(bag);
        var docBag = new DiagnosticBag();
        Document doc = HtmlParser.Parse("<html><body><a href=\"#x\">x</a><a>y</a></body></html>", "t.html", docBag);
        List<Element> anchors = doc.AllElements().Where(e => e.TagName == "a").ToList();
        Assert.That(anchors, Has.Count.EqualTo(2));
        Assert.That(FindDeclaration(sheet, anchors[0], "color")?.Value.Trim(), Is.EqualTo("#0000ee"));
        Assert.That(FindDeclaration(sheet, anchors[0], "text-decoration-line")?.Value.Trim(), Is.EqualTo("underline"));
        Assert.That(FindDeclaration(sheet, anchors[0], "cursor")?.Value.Trim(), Is.EqualTo("pointer"));
        Assert.That(FindDeclaration(sheet, anchors[1], "color"), Is.Null);
    }

    /// <summary>Button defaults: inline-block, sizing, padding, border, colours, font.</summary>
    [Test]
    public void ButtonRule()
    {
        var bag = new DiagnosticBag();
        var sheet = ParseUa(bag);
        Element button = FindByTag(DocWith("button"), "button");
        Assert.That(FindDeclaration(sheet, button, "display")?.Value.Trim(), Is.EqualTo("inline-block"));
        Assert.That(FindDeclaration(sheet, button, "box-sizing")?.Value.Trim(), Is.EqualTo("border-box"));
        Assert.That(FindDeclaration(sheet, button, "padding")?.Value.Trim(), Is.EqualTo("1px 6px"));
        Assert.That(FindDeclaration(sheet, button, "border")?.Value.Trim(), Is.EqualTo("2px solid #767676"));
        Assert.That(FindDeclaration(sheet, button, "background-color")?.Value.Trim(), Is.EqualTo("#efefef"));
        Assert.That(FindDeclaration(sheet, button, "text-align")?.Value.Trim(), Is.EqualTo("center"));
        Assert.That(FindDeclaration(sheet, button, "white-space"), Is.Null);
        Assert.That(FindDeclaration(sheet, button, "font-size")?.Value.Trim(), Is.EqualTo("13.333px"));
        Assert.That(FindDeclaration(sheet, button, "line-height")?.Value.Trim(), Is.EqualTo("normal"));
    }

    /// <summary>hr is a grey 1px rule with 0.5em auto margins.</summary>
    [Test]
    public void HrRule()
    {
        var bag = new DiagnosticBag();
        var sheet = ParseUa(bag);
        Element hr = FindByTag(DocWith("hr"), "hr");
        Assert.That(FindDeclaration(sheet, hr, "border")?.Value.Trim(), Is.EqualTo("1px solid #808080"));
        Assert.That(FindDeclaration(sheet, hr, "margin")?.Value.Trim(), Is.EqualTo("0.5em auto"));
        Assert.That(FindDeclaration(sheet, hr, "color")?.Value.Trim(), Is.EqualTo("#808080"));
    }

    /// <summary>Lists indent 40px; nested lists lose their vertical margins.</summary>
    [Test]
    public void Lists_IndentAndNestedListsAreTight()
    {
        var bag = new DiagnosticBag();
        var sheet = ParseUa(bag);
        var docBag = new DiagnosticBag();
        Document doc = HtmlParser.Parse("<html><body><ul><li><ul><li>x</li></ul></li></ul></body></html>", "t.html", docBag);
        List<Element> uls = doc.AllElements().Where(e => e.TagName == "ul").ToList();
        Assert.That(uls, Has.Count.EqualTo(2));
        Assert.That(FindDeclaration(sheet, uls[0], "margin")?.Value.Trim(), Is.EqualTo("1em 0"));
        Assert.That(FindDeclaration(sheet, uls[0], "padding-left")?.Value.Trim(), Is.EqualTo("40px"));
        Assert.That(FindDeclaration(sheet, uls[1], "margin-top")?.Value.Trim(), Is.EqualTo("0"));
        Assert.That(FindDeclaration(sheet, uls[1], "margin-bottom")?.Value.Trim(), Is.EqualTo("0"));
    }

    /// <summary>Input defaults without a width, so flex containers can stretch it.</summary>
    [Test]
    public void InputDefaults()
    {
        var bag = new DiagnosticBag();
        var sheet = ParseUa(bag);
        Element input = FindByTag(DocWith("input"), "input");
        Assert.That(FindDeclaration(sheet, input, "display")?.Value.Trim(), Is.EqualTo("inline-block"));
        Assert.That(FindDeclaration(sheet, input, "box-sizing")?.Value.Trim(), Is.EqualTo("content-box"));
        Assert.That(FindDeclaration(sheet, input, "width"), Is.Null, "a width would keep a flex container from stretching the field");
        Assert.That(FindDeclaration(sheet, input, "padding")?.Value.Trim(), Is.EqualTo("1px 2px"));
        Assert.That(FindDeclaration(sheet, input, "white-space")?.Value.Trim(), Is.EqualTo("pre"));
        Assert.That(FindDeclaration(sheet, input, "overflow")?.Value.Trim(), Is.EqualTo("hidden"));
    }

    /// <summary>Checkable inputs are 13px, checked turns blue, radios round, hidden none.</summary>
    [Test]
    public void CheckableBoxes_ShrinkAndCheckTurnsBlue()
    {
        var bag = new DiagnosticBag();
        var sheet = ParseUa(bag);
        var docBag = new DiagnosticBag();
        Document doc = HtmlParser.Parse(
            "<html><body><input type=\"checkbox\" checked><input type=\"radio\"><input type=\"hidden\"></body></html>", "t.html", docBag);
        List<Element> inputs = doc.AllElements().Where(e => e.TagName == "input").ToList();
        Assert.That(inputs, Has.Count.EqualTo(3));
        Assert.That(FindDeclaration(sheet, inputs[0], "width")?.Value.Trim(), Is.EqualTo("13px"));
        Assert.That(FindDeclaration(sheet, inputs[0], "height")?.Value.Trim(), Is.EqualTo("13px"));
        Assert.That(FindDeclaration(sheet, inputs[0], "margin")?.Value.Trim(), Is.EqualTo("3px"));
        Assert.That(FindDeclaration(sheet, inputs[0], "padding")?.Value.Trim(), Is.EqualTo("0"));
        Assert.That(FindDeclaration(sheet, inputs[0], "box-sizing")?.Value.Trim(), Is.EqualTo("border-box"));
        Assert.That(FindDeclaration(sheet, inputs[0], "background-color")?.Value.Trim(), Is.EqualTo("#0075ff"));
        Assert.That(FindDeclaration(sheet, inputs[1], "border-radius")?.Value.Trim(), Is.EqualTo("50%"));
        Assert.That(FindDeclaration(sheet, inputs[2], "display")?.Value.Trim(), Is.EqualTo("none"));
    }

    /// <summary>img is inline-block with hidden overflow; label cursor is default.</summary>
    [Test]
    public void ImageAndLabel()
    {
        var bag = new DiagnosticBag();
        var sheet = ParseUa(bag);
        Document doc = DocWith("img", "label");
        Assert.That(FindDeclaration(sheet, FindByTag(doc, "img"), "display")?.Value.Trim(), Is.EqualTo("inline-block"));
        Assert.That(FindDeclaration(sheet, FindByTag(doc, "img"), "overflow")?.Value.Trim(), Is.EqualTo("hidden"));
        Assert.That(FindDeclaration(sheet, FindByTag(doc, "label"), "cursor")?.Value.Trim(), Is.EqualTo("default"));
    }

    /// <summary>The focus-visible outline uses :where (zero specificity) with a 2px outline.</summary>
    [Test]
    public void FocusVisibleRule_UsesZeroSpecificityWhere()
    {
        string text = UserAgentStylesheet.Text;
        int open = text.IndexOf(":where(:focus-visible)", StringComparison.Ordinal);
        Assert.That(open, Is.GreaterThanOrEqualTo(0));
        Assert.That(text.Substring(open), Does.Contain("outline: 2px solid #101010"));
        Assert.That(text.Substring(open), Does.Contain("outline-offset: 0"));
    }

    /// <summary>No rule repeats a property/value pair.</summary>
    [Test]
    public void EveryDeclarationPair_IsUniqueWithinItsRule()
    {
        var bag = new DiagnosticBag();
        var sheet = ParseUa(bag);
        foreach (StyleRule rule in sheet.Rules)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (Declaration d in rule.Declarations)
            {
                string key = d.Property + ":" + d.Value.Trim() + (d.Important ? " !" : "");
                Assert.That(seen.Add(key), Is.True, $"rule order {rule.Order} duplicates {key}");
            }
        }
    }

    /// <summary>Truncated/mutated sheet text never throws and stays bounded.</summary>
    [Test]
    public void Fuzz_TruncatedAndMutatedText_NeverThrowsAndStaysBounded()
    {
        var rng = new Random(12345);
        string text = UserAgentStylesheet.Text;
        for (int trial = 0; trial < 200; trial++)
        {
            int cut = rng.Next(0, text.Length + 1);
            string mutated = text.Substring(0, cut);
            int flips = rng.Next(0, 6);
            var chars = mutated.ToCharArray();
            for (int f = 0; f < flips && chars.Length > 0; f++)
                chars[rng.Next(chars.Length)] = (char)rng.Next(32, 127);
            var bag = new DiagnosticBag();
            Stylesheet sheet = CssParser.Parse(new string(chars), "fuzz.css", 1, bag);
            Assert.That(sheet, Is.Not.Null);
            Assert.That(sheet.Rules.Count, Is.LessThanOrEqualTo(MaxRules));
        }
    }

    /// <summary>Repeated parsing of the sheet completes clean.</summary>
    [Test]
    public void Load_RepeatedParse_Completes()
    {
        for (int i = 0; i < 200; i++)
        {
            var bag = new DiagnosticBag();
            Stylesheet sheet = ParseUa(bag);
            Assert.That(sheet.Rules.Count, Is.GreaterThan(0));
            Assert.That(bag.Items, Is.Empty);
        }
    }
}
