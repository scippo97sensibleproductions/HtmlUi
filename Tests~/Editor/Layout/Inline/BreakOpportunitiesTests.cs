using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HtmlUi.Css;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Layout.Inline;

/// <summary>Line-break opportunities of flattened inline content, checked as text with | at each break.</summary>
public sealed class BreakOpportunitiesTests
{
    /// <summary>Turns the result into the text with | before every character a line may end in front of.</summary>
    private static string Mark(InlineContent content)
    {
        var breaks = BreakOpportunities.Find(content);
        var text = new StringBuilder(content.Text.Length + breaks.Length);
        for (int i = 0; i < content.Text.Length; i++)
        {
            if (i > 0 && breaks[i]) text.Append('|');
            text.Append(content.Text[i]);
        }
        return text.ToString();
    }

    /// <summary>One text item over the whole string in a box of the given white-space mode.</summary>
    private static InlineContent Of(string text, WhiteSpace mode = WhiteSpace.Normal)
    {
        LayoutBox container = TestBoxes.Box(Display.Block, s => s.WhiteSpace = mode);
        var textBox = new LayoutBox { Kind = BoxKind.Text, Text = text, Style = container.Style };
        return new InlineContent(text, [new InlineItem(InlineItemKind.Text, textBox, 0, text.Length)]);
    }

    /// <summary>Several text items side by side, each in its own style, as a span boundary would flatten.</summary>
    private static InlineContent OfSpans(params (string Text, WhiteSpace Mode)[] spans)
    {
        LayoutBox container = TestBoxes.Box(Display.Block);
        var items = new List<InlineItem>();
        var text = new StringBuilder();
        foreach (var (part, mode) in spans)
        {
            var style = new ComputedStyle { WhiteSpace = mode };
            var box = new LayoutBox { Kind = BoxKind.Text, Text = part, Style = style };
            items.Add(new InlineItem(InlineItemKind.Text, box, text.Length, part.Length));
            text.Append(part);
        }
        string all = text.ToString();
        return new InlineContent(all, items.ToArray());
    }

    /// <summary>Text with one atomic box per \uFFFC, each its own item in a normal container.</summary>
    private static InlineContent WithAtomics(string text)
    {
        LayoutBox container = TestBoxes.Box(Display.Block);
        var items = new List<InlineItem>();
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == InlineContent.AtomicChar)
            {
                var box = new LayoutBox { Kind = BoxKind.Element, Style = container.Style, Parent = container };
                items.Add(new InlineItem(InlineItemKind.Atomic, box, i, 1));
            }
            else
            {
                var box = new LayoutBox { Kind = BoxKind.Text, Text = text[i].ToString(), Style = container.Style };
                items.Add(new InlineItem(InlineItemKind.Text, box, i, 1));
            }
        }
        return new InlineContent(text, items.ToArray());
    }

    /// <summary>Spaces break after them and never before them.</summary>
    [Test]
    public void Spaces_break_after_them_and_never_before_them()
    {
        Assert.That(Mark(Of("one two  three")), Is.EqualTo("one |two  |three"));
        Assert.That(Mark(Of("a b")), Is.EqualTo("a |b"));
        Assert.That(Mark(Of("a  b")), Is.EqualTo("a  |b"));
    }

    /// <summary>A hyphen breaks only between words.</summary>
    [Test]
    public void A_hyphen_breaks_only_between_words()
    {
        Assert.That(Mark(Of("well-known")), Is.EqualTo("well-|known"));
        Assert.That(Mark(Of("a-5")), Is.EqualTo("a-5"));
        Assert.That(Mark(Of("-x")), Is.EqualTo("-x"));
        Assert.That(Mark(Of("well-known a-5 -x")), Is.EqualTo("well-|known |a-5 |-x"));
    }

    /// <summary>An element border is no break.</summary>
    [Test]
    public void An_element_border_is_no_break()
    {
        Assert.That(Mark(OfSpans(("foo", WhiteSpace.Normal), ("bar baz", WhiteSpace.Normal))), Is.EqualTo("foobar |baz"));
    }

    /// <summary>A non breaking space pins its neighbours.</summary>
    [Test]
    public void A_non_breaking_space_pins_its_neighbours()
    {
        Assert.That(Mark(Of("a\u00A0b")), Is.EqualTo("a\u00A0b"));
        Assert.That(Mark(Of("a b\u00A0c d")), Is.EqualTo("a |b\u00A0c |d"));
    }

    /// <summary>No wrap and pre suppress breaks inside them.</summary>
    [Test]
    public void NoWrap_and_Pre_suppress_breaks_inside_them()
    {
        Assert.That(Mark(OfSpans(("aa ", WhiteSpace.Normal), ("bb cc", WhiteSpace.NoWrap), (" dd", WhiteSpace.Normal))),
            Is.EqualTo("aa |bb cc |dd"));
        Assert.That(Mark(Of("a b", WhiteSpace.Pre)), Is.EqualTo("a b"));
        Assert.That(Mark(Of("a b", WhiteSpace.PreWrap)), Is.EqualTo("a |b"));
    }

    /// <summary>Atomic boxes break on both sides.</summary>
    [Test]
    public void Atomic_boxes_break_on_both_sides()
    {
        Assert.That(Mark(WithAtomics("a\uFFFC\uFFFCb")), Is.EqualTo("a|\uFFFC|\uFFFC|b"));
        Assert.That(Mark(WithAtomics("\uFFFC,")), Is.EqualTo("\uFFFC|,"));
    }

    /// <summary>East asian breaks except at closing and opening marks.</summary>
    [Test]
    public void East_Asian_breaks_except_at_closing_and_opening_marks()
    {
        Assert.That(Mark(Of("\u5B57\u5B57\u3002\u5B57")), Is.EqualTo("\u5B57|\u5B57\u3002|\u5B57"));
        Assert.That(Mark(Of("\u5B57\uFF08\u5B57\uFF09\u5B57")), Is.EqualTo("\u5B57|\uFF08\u5B57\uFF09|\u5B57"));
        Assert.That(Mark(Of("a\u5B57b")), Is.EqualTo("a|\u5B57|b"));
    }

    /// <summary>Emoji sequences stay together.</summary>
    [Test]
    public void Emoji_sequences_stay_together()
    {
        // Woman + ZWJ + computer: no break before or after the joiner.
        Assert.That(Mark(Of("\uD83D\uDC69\u200D\uD83D\uDCBBx")), Is.EqualTo("\uD83D\uDC69\u200D\uD83D\uDCBBx"));
        // Heart + variation selector: the selector sticks to its base.
        Assert.That(Mark(Of("a\u2764\uFE0F b")), Is.EqualTo("a\u2764\uFE0F |b"));
    }

    /// <summary>A combining mark sticks to its base.</summary>
    [Test]
    public void A_combining_mark_sticks_to_its_base()
    {
        Assert.That(Mark(Of("e\u0301 b")), Is.EqualTo("e\u0301 |b"));
    }

    /// <summary>A zero width space breaks after it.</summary>
    [Test]
    public void A_zero_width_space_breaks_after_it()
    {
        Assert.That(Mark(Of("a\u200Bb")), Is.EqualTo("a\u200B|b"));
    }

    /// <summary>Empty text gives an empty array.</summary>
    [Test]
    public void Empty_text_gives_an_empty_array()
    {
        Assert.That(BreakOpportunities.Find(Of("")), Is.Empty);
        Assert.That(Mark(Of("")), Is.Empty);
    }

    /// <summary>A surrogate pair is never split.</summary>
    [Test]
    public void A_surrogate_pair_is_never_split()
    {
        Assert.That(Mark(Of("a\uD83D\uDE00b")), Is.EqualTo("a\uD83D\uDE00b"));
    }

    /// <summary>Seeded fuzz: never throws and stays in bounds - never throws and stays bounded.</summary>
    [Test]
    public void Seeded_fuzz_never_throws_and_stays_in_bounds()
    {
        var random = new Random(12345);
        char[] pool = ['a', 'b', '1', '-', ' ', '\u00A0', '\u5B57', '\u3002', '\uFF08', '\u200D', '\u200B', '\u0301', '\uFFFC'];
        for (int caseIndex = 0; caseIndex < 500; caseIndex++)
        {
            int length = random.Next(0, 40);
            var text = new char[length];
            for (int i = 0; i < length; i++) text[i] = pool[random.Next(pool.Length)];
            var breaks = BreakOpportunities.Find(WithAtomics(new string(text)));
            Assert.That(breaks.Length, Is.EqualTo(length));
            if (length > 0) Assert.That(breaks[0], Is.False);
        }
    }

    /// <summary>Thousands of characters finish in one pass.</summary>
    [Test]
    public void Thousands_of_characters_finish_in_one_pass()
    {
        string text = string.Concat(Enumerable.Repeat("word ", 4000));
        var breaks = BreakOpportunities.Find(Of(text));
        Assert.That(breaks.Length, Is.EqualTo(text.Length));
        Assert.That(breaks.Count(b => b), Is.EqualTo(3999));
    }
}
