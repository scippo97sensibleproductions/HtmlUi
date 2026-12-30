using System;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Layout;

/// <summary>Tests for flattening inline boxes into text plus items, with values worked out from the rules by hand.</summary>
internal sealed class InlineContentBuilderTests
{
    /// <summary>Document owning the shared &lt;br&gt; element.</summary>
    private static readonly Document BrOwner = new();

    /// <summary>Normal collapses whitespace and keeps trailing space.</summary>
    [Test]
    public void NormalCollapsesWhitespaceAndKeepsTrailingSpace()
    {
        var content = BuildStyled(WhiteSpace.Normal, TextBox(" a  b\n\tc "));
        AssertText(content, "a b c ");
        AssertItems(content, (InlineItemKind.Text, 0, 6));
    }

    /// <summary>Space before span belongs to first text.</summary>
    [Test]
    public void SpaceBeforeSpanBelongsToFirstText()
    {
        var first = TextBox("a ");
        var inside = TextBox(" b");
        var content = Build(first, Span(inside), TextBox(" c"));
        AssertText(content, "a b c");
        AssertItems(content,
            (InlineItemKind.Text, 0, 2), (InlineItemKind.Open, 2, 0), (InlineItemKind.Text, 2, 1),
            (InlineItemKind.Close, 3, 0), (InlineItemKind.Text, 3, 2));
        Assert.AreSame(first, content.Items[0].Box);
        Assert.AreSame(inside, content.Items[2].Box);
    }

    /// <summary>Space inside closed span swallows following space.</summary>
    [Test]
    public void SpaceInsideClosedSpanSwallowsFollowingSpace()
    {
        var content = Build(Span(TextBox("a ")), TextBox(" b"));
        AssertText(content, "a b");
        AssertItems(content,
            (InlineItemKind.Open, 0, 0), (InlineItemKind.Text, 0, 2),
            (InlineItemKind.Close, 2, 0), (InlineItemKind.Text, 2, 1));
    }

    /// <summary>Pre line removes spaces before break.</summary>
    [Test]
    public void PreLineRemovesSpacesBeforeBreak()
    {
        var textBox = TextBox("a  \n  b");
        var content = BuildStyled(WhiteSpace.PreLine, textBox);
        AssertText(content, "ab");
        AssertItems(content,
            (InlineItemKind.Text, 0, 1), (InlineItemKind.Break, 1, 0), (InlineItemKind.Text, 1, 1));
        Assert.AreSame(textBox, content.Items[1].Box);
    }

    /// <summary>Pre keeps spaces expands tab and treats cr lf as one break.</summary>
    [Test]
    public void PreKeepsSpacesExpandsTabAndTreatsCrLfAsOneBreak()
    {
        var textBox = TextBox("a\t b\r\nc");
        var content = BuildStyled(WhiteSpace.Pre, textBox);
        Assert.AreEqual("a" + new string(' ', 8) + "bc", content.Text);
        AssertItems(content,
            (InlineItemKind.Text, 0, 10), (InlineItemKind.Break, 10, 0), (InlineItemKind.Text, 10, 1));
        Assert.AreSame(textBox, content.Items[1].Box);
    }

    /// <summary>No wrap collapses without breaks.</summary>
    [Test]
    public void NoWrapCollapsesWithoutBreaks()
    {
        var content = BuildStyled(WhiteSpace.NoWrap, TextBox("a \t\n b"));
        AssertText(content, "a b");
        AssertItems(content, (InlineItemKind.Text, 0, 3));
    }

    /// <summary>Only white space in normal gives empty text and no text item.</summary>
    [Test]
    public void OnlyWhiteSpaceInNormalGivesEmptyTextAndNoTextItem()
    {
        var content = Build(TextBox(" \t\n\r\f "));
        AssertText(content, "");
        Assert.AreEqual(0, content.Items.Length);
    }

    /// <summary>Break between spaces drops following space.</summary>
    [Test]
    public void BreakBetweenSpacesDropsFollowingSpace()
    {
        var br = Br();
        var content = Build(TextBox("a "), br, TextBox(" b"));
        AssertText(content, "a b");
        AssertItems(content,
            (InlineItemKind.Text, 0, 2), (InlineItemKind.Break, 2, 0), (InlineItemKind.Text, 2, 1));
        Assert.AreSame(br, content.Items[1].Box);
    }

    /// <summary>Atomic between spaces does not swallow spaces.</summary>
    [Test]
    public void AtomicBetweenSpacesDoesNotSwallowSpaces()
    {
        var atomic = AtomicBox();
        var content = Build(TextBox("a "), atomic, TextBox(" b"));
        Assert.AreEqual("a \uFFFC b", content.Text);
        AssertItems(content,
            (InlineItemKind.Text, 0, 2), (InlineItemKind.Atomic, 2, 1), (InlineItemKind.Text, 3, 2));
        Assert.AreSame(atomic, content.Items[1].Box);
    }

    /// <summary>Nested tree items are in order with starts.</summary>
    [Test]
    public void NestedTreeItemsAreInOrderWithStarts()
    {
        var outOfFlow = TestBoxes.Box(Display.Block, s => s.Position = Position.Absolute, TextBox("x"));
        var inner = Span(TextBox("c"));
        var outer = Span(TextBox("b"), inner, outOfFlow, TextBox("d"));
        var content = Build(TextBox("a"), outer, TextBox("e"));
        AssertText(content, "abcde");
        AssertItems(content,
            (InlineItemKind.Text, 0, 1), (InlineItemKind.Open, 1, 0), (InlineItemKind.Text, 1, 1),
            (InlineItemKind.Open, 2, 0), (InlineItemKind.Text, 2, 1), (InlineItemKind.Close, 3, 0),
            (InlineItemKind.OutOfFlow, 3, 0), (InlineItemKind.Text, 3, 1), (InlineItemKind.Close, 4, 0),
            (InlineItemKind.Text, 4, 1));
        Assert.AreSame(inner, content.Items[3].Box);
        Assert.AreSame(outOfFlow, content.Items[6].Box);
    }

    /// <summary>Uppercase and lowercase are invariant.</summary>
    [Test]
    public void UppercaseAndLowercaseAreInvariant()
    {
        AssertText(BuildStyled(WhiteSpace.Normal, TextTransform.Uppercase, TextBox("aBc def")), "ABC DEF");
        AssertText(BuildStyled(WhiteSpace.Normal, TextTransform.Lowercase, TextBox("AbC DEF")), "abc def");
    }

    /// <summary>Capitalize handles apostrophes digits and spaces.</summary>
    [Test]
    public void CapitalizeHandlesApostrophesDigitsAndSpaces()
    {
        var content = BuildStyled(WhiteSpace.Normal, TextTransform.Capitalize, TextBox("it's o'neil 2bc de"));
        AssertText(content, "It's O'neil 2bc De");
    }

    /// <summary>Capitalize continues over element borders.</summary>
    [Test]
    public void CapitalizeContinuesOverElementBorders()
    {
        var content = BuildStyled(WhiteSpace.Normal, TextTransform.Capitalize,
            SpanStyled(WhiteSpace.Normal, TextTransform.Capitalize, TextBox("a")), TextBox("bc"));
        AssertText(content, "Abc");
        var afterPlain = BuildStyled(WhiteSpace.Normal, TextTransform.Capitalize,
            SpanStyled(WhiteSpace.Normal, TextTransform.None, TextBox("a")), TextBox("bc"));
        AssertText(afterPlain, "Abc");
        var resetSpan = BuildStyled(WhiteSpace.Normal, TextTransform.Capitalize,
            SpanStyled(WhiteSpace.Normal, TextTransform.None, TextBox("a ")), TextBox("bc"));
        AssertText(resetSpan, "A Bc");
    }

    /// <summary>Deep nesting does not crash.</summary>
    [Test]
    public void DeepNestingDoesNotCrash()
    {
        LayoutBox current = TextBox("x");
        for (int i = 0; i < 1000; i++) current = Span(current);
        InlineContent content = null;
        Assert.DoesNotThrow(() => content = InlineContentBuilder.Build(current));
        Assert.IsNotNull(content);
    }

    /// <summary>Kept pre space does not swallow following collapsed space.</summary>
    [Test]
    public void KeptPreSpaceDoesNotSwallowFollowingCollapsedSpace()
    {
        var content = BuildStyled(WhiteSpace.Pre, TextBox("a "),
            TextBoxStyled(WhiteSpace.Normal, " b"));
        AssertText(content, "a  b");
    }

    /// <summary>Cr lf and lone cr are single breaks in pre line.</summary>
    [Test]
    public void CrLfAndLoneCrAreSingleBreaksInPreLine()
    {
        var content = BuildStyled(WhiteSpace.PreLine, TextBox("a\r\nb\rc"));
        AssertText(content, "abc");
        AssertItems(content,
            (InlineItemKind.Text, 0, 1), (InlineItemKind.Break, 1, 0),
            (InlineItemKind.Text, 1, 1), (InlineItemKind.Break, 2, 0), (InlineItemKind.Text, 2, 1));
    }

    /// <summary>Pre line trailing space is trimmed across a span.</summary>
    [Test]
    public void PreLineTrailingSpaceIsTrimmedAcrossASpan()
    {
        var content = BuildStyled(WhiteSpace.PreLine,
            SpanStyled(WhiteSpace.PreLine, TextTransform.None, TextBox("a ")),
            TextBoxStyled(WhiteSpace.PreLine, " \n b"));
        AssertText(content, "ab");
    }

    /// <summary>Seeded fuzz: completes - never throws and stays bounded.</summary>
    [Test]
    public void SeededFuzzCompletes()
    {
        var random = new SeededRandom(12345);
        for (int trial = 0; trial < 200; trial++)
        {
            LayoutBox[] children = new LayoutBox[20];
            for (int i = 0; i < children.Length; i++)
            {
                string sample = RandomSample(random);
                children[i] = random.Next(4) == 0 ? Span(TextBox(sample)) : TextBox(sample);
            }
            var content = InlineContentBuilder.Build(Container(children));
            Assert.IsNotNull(content);
            int expectedLength = 0;
            foreach (var item in content.Items)
            {
                if (item.Kind == InlineItemKind.Text) expectedLength += item.Length;
                else if (item.Kind == InlineItemKind.Atomic) expectedLength += 1;
            }
            Assert.AreEqual(content.Text.Length, expectedLength);
            foreach (var item in content.Items)
            {
                Assert.GreaterOrEqual(item.Start, 0);
                Assert.LessOrEqual(item.End, content.Text.Length);
            }
        }
    }

    /// <summary>Load thousands complete.</summary>
    [Test]
    public void LoadThousandsComplete()
    {
        LayoutBox[] children = new LayoutBox[10000];
        for (int i = 0; i < children.Length; i++)
        {
            children[i] = TextBox(i % 10 == 0 ? "a \n b " : "x ");
        }
        var content = InlineContentBuilder.Build(Container(children));
        Assert.AreEqual(22000, content.Text.Length);
        Assert.Greater(content.Items.Length, 0);
    }

    /// <summary>Random sample.</summary>
    private static string RandomSample(SeededRandom random)
    {
        const string alphabet = "ab \t\n\r\f'2";
        char[] chars = new char[random.Next(0, 16)];
        for (int i = 0; i < chars.Length; i++) chars[i] = alphabet[random.Next(alphabet.Length)];
        return new string(chars);
    }

    /// <summary>Build.</summary>
    private static InlineContent Build(params LayoutBox[] children) =>
        InlineContentBuilder.Build(Container(children));

    /// <summary>Container.</summary>
    private static LayoutBox Container(params LayoutBox[] children)
    {
        var box = new LayoutBox
        {
            Kind = BoxKind.Element,
            Style = new ComputedStyle { Display = Display.Block },
            Display = Display.Block,
        };
        foreach (var child in children)
        {
            child.Parent = box;
            box.ChildList.Add(child);
        }
        return box;
    }

    /// <summary>Build styled.</summary>
    private static InlineContent BuildStyled(WhiteSpace whiteSpace, params LayoutBox[] children)
    {
        foreach (var child in children) ApplyStyle(child, whiteSpace, TextTransform.None);
        return Build(children);
    }

    private static InlineContent BuildStyled(WhiteSpace whiteSpace, TextTransform transform,
        params LayoutBox[] children)
    {
        foreach (var child in children) ApplyStyle(child, whiteSpace, transform);
        return Build(children);
    }

    /// <summary>Apply style.</summary>
    private static void ApplyStyle(LayoutBox box, WhiteSpace whiteSpace, TextTransform transform)
    {
        box.Style = new ComputedStyle
        {
            Display = box.Display,
            WhiteSpace = whiteSpace,
            TextTransform = transform,
        };
        foreach (var child in box.Children) ApplyStyle(child, whiteSpace, transform);
    }

    /// <summary>Text box.</summary>
    private static LayoutBox TextBox(string text) => TestBoxes.Text(text);

    /// <summary>Text box styled.</summary>
    private static LayoutBox TextBoxStyled(WhiteSpace whiteSpace, string text)
    {
        var box = TextBox(text);
        box.Style = new ComputedStyle { WhiteSpace = whiteSpace };
        return box;
    }

    /// <summary>Span.</summary>
    private static LayoutBox Span(params LayoutBox[] children) =>
        TestBoxes.Box(Display.Inline, null, children);

    private static LayoutBox SpanStyled(WhiteSpace whiteSpace, TextTransform transform,
        params LayoutBox[] children)
    {
        var box = TestBoxes.Box(Display.Inline, s =>
        {
            s.WhiteSpace = whiteSpace;
            s.TextTransform = transform;
        }, children);
        foreach (var child in box.Children)
        {
            if (child.Kind == BoxKind.Text)
            {
                child.Style = new ComputedStyle
                {
                    Display = Display.Inline,
                    WhiteSpace = whiteSpace,
                    TextTransform = transform,
                };
            }
        }
        return box;
    }

    /// <summary>Br.</summary>
    private static LayoutBox Br()
    {
        var box = new LayoutBox
        {
            Kind = BoxKind.Element,
            Element = BrOwner.CreateElement("br"),
            Style = new ComputedStyle { Display = Display.Inline },
            Display = Display.Inline,
        };
        return box;
    }

    /// <summary>Atomic box.</summary>
    private static LayoutBox AtomicBox() =>
        TestBoxes.Box(Display.InlineBlock, null, TextBox("x"));

    /// <summary>Assert text.</summary>
    private static void AssertText(InlineContent content, string expected) =>
        Assert.AreEqual(expected, content.Text);

    private static void AssertItems(InlineContent content, params (InlineItemKind Kind, int Start, int Length)[] expected)
    {
        Assert.AreEqual(expected.Length, content.Items.Length,
            "items: " + string.Join(", ", content.Items));
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.AreEqual(expected[i].Kind, content.Items[i].Kind, "item " + i);
            Assert.AreEqual(expected[i].Start, content.Items[i].Start, "item " + i);
            Assert.AreEqual(expected[i].Length, content.Items[i].Length, "item " + i);
        }
    }
}
