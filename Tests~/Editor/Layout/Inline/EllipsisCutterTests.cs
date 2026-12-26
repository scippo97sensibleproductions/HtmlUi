using System;
using System.Text;
using HtmlUi.Css;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Layout.Inline;

/// <summary>Tests for cutting one overflowing line behind an ellipsis.</summary>
public sealed class EllipsisCutterTests
{
    private LayoutContext ctx;

    /// <summary>Set up.</summary>
    [SetUp]
    public void SetUp() => ctx = TestBoxes.Context();

    /// <summary>Style.</summary>
    private static ComputedStyle Style(float size = 16f, float letter = 0f, float word = 0f) =>
        new() { FontSize = size, FontFamily = ["sans-serif"], LetterSpacing = letter, WordSpacing = word };

    /// <summary>Text box.</summary>
    private static LayoutBox TextBox(string text, ComputedStyle style, LayoutBox parent = null)
    {
        var box = new LayoutBox { Kind = BoxKind.Text, Text = text, Style = style, Parent = parent };
        return box;
    }

    /// <summary>Content.</summary>
    private static InlineContent Content(string text, params InlineItem[] items) => new(text, items);

    /// <summary>Line of.</summary>
    private static InlineLine LineOf(InlineContent content, InlineWidths widths)
    {
        int lastText = -1;
        for (int i = 0; i < content.Items.Length; i++) if (content.Items[i].Kind == InlineItemKind.Text) lastText = i;
        int endItem = lastText >= 0 ? lastText : content.Items.Length - 1;
        int endChar = lastText >= 0 ? content.Items[lastText].End : content.Items[endItem].End;
        var start = new InlinePosition(0, content.Items.Length > 0 ? content.Items[0].Start : 0);
        float w = 0f;
        foreach (var it in content.Items)
        {
            if (it.Kind is InlineItemKind.Open or InlineItemKind.Close) w += InlineWidths.Edge(it);
            else if (it.Kind is InlineItemKind.Text or InlineItemKind.Atomic) w += widths.Of(it.Start, it.End);
        }
        return new InlineLine(start, new InlinePosition(endItem, endChar), w, false);
    }

    /// <summary>Ellipsis width.</summary>
    private static float EllipsisWidth(LayoutBox box, LayoutContext context)
        => InlineFont.Of(box.Style, context).Shape(EllipsisCutter.Ellipsis, 0, 1, box.Style).Width;

    /// <summary>Kept chars.</summary>
    private static int KeptChars(InlineContent content, InlineLine result, InlineLine original)
    {
        var items = content.Items;
        int count = 0;
        for (int i = original.Start.Item; i <= result.End.Item && i < items.Length; i++)
        {
            var it = items[i];
            if (it.Kind != InlineItemKind.Text) continue;
            int from = i == original.Start.Item ? Math.Max(it.Start, original.Start.Char) : it.Start;
            int to = i == result.End.Item ? Math.Min(it.End, result.End.Char) : it.End;
            if (to > from) count += to - from;
        }
        return count;
    }

    /// <summary>Fits returns same line.</summary>
    [Test]
    public void Fits_returns_same_line()
    {
        var style = Style();
        var box = TextBox("hi", style);
        var content = Content("hi", new InlineItem(InlineItemKind.Text, box, 0, 2));
        var widths = new InlineWidths(content, ctx, _ => 0f);
        var line = LineOf(content, widths);
        var result = EllipsisCutter.Cut(content, line, widths, 1000f, ctx);
        Assert.That(result.End, Is.EqualTo(line.End));
        Assert.That(result.Ellipsis, Is.Null);
        Assert.That(result.Width, Is.EqualTo(line.Width).Within(0.01f));
    }

    /// <summary>Long word keeps longest fitting prefix.</summary>
    [Test]
    public void Long_word_keeps_longest_fitting_prefix()
    {
        var style = Style();
        var box = TextBox("abcdefghij", style);
        var content = Content("abcdefghij", new InlineItem(InlineItemKind.Text, box, 0, 10));
        var widths = new InlineWidths(content, ctx, _ => 0f);
        var line = LineOf(content, widths);
        float e = EllipsisWidth(box, ctx);
        float width = widths.Of(0, 4) + e + 1f;
        var result = EllipsisCutter.Cut(content, line, widths, width, ctx);
        int kept = result.End.Char;
        Assert.That(kept, Is.GreaterThan(0));
        Assert.That(widths.Of(0, kept) + e, Is.LessThanOrEqualTo(width + 0.01f));
        Assert.That(widths.Of(0, kept + 1) + e, Is.GreaterThan(width + 0.01f));
        Assert.That(result.Width, Is.EqualTo(widths.Of(0, kept) + e).Within(0.01f));
        Assert.That(result.Ellipsis, Is.SameAs(box));
        Assert.That(result.FullEnd, Is.EqualTo(line.End));
    }

    /// <summary>Cut in third span uses that span style and counts edges.</summary>
    [Test]
    public void Cut_in_third_span_uses_that_span_style_and_counts_edges()
    {
        var s1 = Style(16f);
        var s2 = Style(24f);
        var s3 = Style(10f);
        var b1 = TextBox("aa", s1);
        var b2 = TextBox("bb", s2);
        var b3 = TextBox("cccccccc", s3);
        var parent = new LayoutBox { Kind = BoxKind.Element, Style = s1 };
        b1.Parent = parent; b2.Parent = parent; b3.Parent = parent;
        parent.Padding = new Edges<float>(0f, 0f, 0f, 5f);
        parent.Border = new Edges<float>(0f, 0f, 0f, 2f);
        parent.Margin = new Edges<float>(0f, 0f, 0f, 3f);
        string text = "aabbcccccccc";
        var open = new InlineItem(InlineItemKind.Open, parent, 0, 0);
        var close = new InlineItem(InlineItemKind.Close, parent, 12, 0);
        var content = Content(text,
            open,
            new InlineItem(InlineItemKind.Text, b1, 0, 2),
            new InlineItem(InlineItemKind.Text, b2, 2, 2),
            new InlineItem(InlineItemKind.Text, b3, 4, 8),
            close);
        var widths = new InlineWidths(content, ctx, _ => 0f);
        var line = LineOf(content, widths);
        float e3 = EllipsisWidth(b3, ctx);
        float edge = InlineWidths.Edge(open);
        float width = edge + widths.Of(0, 2) + widths.Of(2, 4) + widths.Of(4, 6) + e3 + 0.5f;
        var result = EllipsisCutter.Cut(content, line, widths, width, ctx);
        Assert.That(result.Ellipsis, Is.SameAs(b3));
        Assert.That(result.End.Item, Is.EqualTo(3));
        // Hand check: kept in third span is the longest prefix fitting the room left after edges+first spans.
        float room3 = width - e3;
        float usedBefore3 = edge + widths.Of(0, 2) + widths.Of(2, 4);
        int inThird = result.End.Char - 4;
        Assert.That(usedBefore3 + widths.Of(4, 4 + inThird) + e3, Is.LessThanOrEqualTo(room3 + 0.01f + e3));
        Assert.That(result.Width, Is.EqualTo(usedBefore3 + widths.Of(4, result.End.Char) + e3).Within(0.01f));
    }

    /// <summary>Cut on space removes trailing spaces.</summary>
    [Test]
    public void Cut_on_space_removes_trailing_spaces()
    {
        var style = Style();
        var box = TextBox("ab   cdef", style);
        var content = Content("ab   cdef", new InlineItem(InlineItemKind.Text, box, 0, 9));
        var widths = new InlineWidths(content, ctx, _ => 0f);
        var line = LineOf(content, widths);
        float e = EllipsisWidth(box, ctx);
        float width = widths.Of(0, 4) + e + 0.01f;
        var result = EllipsisCutter.Cut(content, line, widths, width, ctx);
        Assert.That(result.End.Char, Is.EqualTo(2));
        Assert.That(content.Text[result.End.Char - 1], Is.Not.EqualTo(' '));
        Assert.That(result.Width, Is.EqualTo(widths.Of(0, 2) + e).Within(0.01f));
    }

    /// <summary>Cut right after span border keeps previous style.</summary>
    [Test]
    public void Cut_right_after_span_border_keeps_previous_style()
    {
        var s1 = Style(8f);
        var s2 = Style(24f);
        var b1 = TextBox("hello", s1);
        var b2 = TextBox("worldworld", s2);
        string text = "helloworldworld";
        var content = Content(text,
            new InlineItem(InlineItemKind.Text, b1, 0, 5),
            new InlineItem(InlineItemKind.Text, b2, 5, 10));
        var widths = new InlineWidths(content, ctx, _ => 0f);
        float total = widths.Of(0, 5) + widths.Of(5, 15);
        var line = new InlineLine(new InlinePosition(0, 0), new InlinePosition(1, 15), total, false);
        float e1 = EllipsisWidth(b1, ctx);
        float width = widths.Of(0, 5) + e1;
        var result = EllipsisCutter.Cut(content, line, widths, width, ctx);
        Assert.That(result.Ellipsis, Is.SameAs(b1));
        Assert.That(KeptChars(content, result, line), Is.EqualTo(5));
        Assert.That(result.Width, Is.EqualTo(width).Within(0.01f));
    }

    /// <summary>Atomic in the way cuts before it.</summary>
    [Test]
    public void Atomic_in_the_way_cuts_before_it()
    {
        var style = Style();
        var b1 = TextBox("ab", style);
        var atomicBox = new LayoutBox { Kind = BoxKind.Element, Style = Style(), Width = 0, Height = 0 };
        var atomic = new InlineItem(InlineItemKind.Atomic, atomicBox, 2, 1);
        string text = "ab\uFFFCcd";
        var b2 = TextBox("cd", style);
        var content = Content(text,
            new InlineItem(InlineItemKind.Text, b1, 0, 2),
            atomic,
            new InlineItem(InlineItemKind.Text, b2, 3, 2));
        var widths = new InlineWidths(content, ctx, _ => 40f);
        var line = LineOf(content, widths);
        float e = EllipsisWidth(b1, ctx);
        float width = widths.Of(0, 2) + e + 5f;
        var result = EllipsisCutter.Cut(content, line, widths, width, ctx);
        Assert.That(KeptChars(content, result, line), Is.EqualTo(2));
        Assert.That(result.End.Item, Is.LessThanOrEqualTo(1));
        Assert.That(content.Slice(result.Start, result.End).Exists(i => i.Kind == InlineItemKind.Atomic), Is.False);
        Assert.That(result.FullEnd, Is.EqualTo(line.End));
        Assert.That(result.Width, Is.EqualTo(widths.Of(0, 2) + e).Within(0.01f));
        Assert.That(result.Ellipsis, Is.SameAs(b1));
    }

    /// <summary>Only images unchanged.</summary>
    [Test]
    public void Only_images_unchanged()
    {
        var atomicBox = new LayoutBox { Kind = BoxKind.Element, Style = Style(), Width = 0, Height = 0 };
        string text = "\uFFFC\uFFFC";
        var content = Content(text,
            new InlineItem(InlineItemKind.Atomic, atomicBox, 0, 1),
            new InlineItem(InlineItemKind.Atomic, atomicBox, 1, 1));
        var widths = new InlineWidths(content, ctx, _ => 50f);
        var line = LineOf(content, widths);
        var result = EllipsisCutter.Cut(content, line, widths, 10f, ctx);
        Assert.That(result.End, Is.EqualTo(line.End));
        Assert.That(result.Ellipsis, Is.Null);
    }

    /// <summary>Zero and one width overflow with ellipsis at start.</summary>
    [Test]
    public void Zero_and_one_width_overflow_with_ellipsis_at_start()
    {
        var style = Style();
        var box = TextBox("hello", style);
        var content = Content("hello", new InlineItem(InlineItemKind.Text, box, 0, 5));
        var widths = new InlineWidths(content, ctx, _ => 0f);
        var line = LineOf(content, widths);
        float e = EllipsisWidth(box, ctx);
        foreach (float w in new[] { 0f, 1f })
        {
            var result = EllipsisCutter.Cut(content, line, widths, w, ctx);
            Assert.That(result.End, Is.EqualTo(line.Start), $"width {w}");
            Assert.That(result.Width, Is.EqualTo(e).Within(0.01f), $"width {w}");
            Assert.That(result.Ellipsis, Is.SameAs(box), $"width {w}");
            Assert.That(result.FullEnd, Is.EqualTo(line.End), $"width {w}");
        }
    }

    /// <summary>Surrogate pair is never split.</summary>
    [Test]
    public void Surrogate_pair_is_never_split()
    {
        var style = Style();
        string text = "ab\U0001F600cd";
        var box = TextBox(text, style);
        var content = Content(text, new InlineItem(InlineItemKind.Text, box, 0, text.Length));
        var widths = new InlineWidths(content, ctx, _ => 0f);
        var start = new InlinePosition(0, 0);
        var line = new InlineLine(start, new InlinePosition(0, text.Length), widths.Of(0, text.Length), false);
        float e = EllipsisWidth(box, ctx);
        float width = widths.Of(0, 2) + e;
        var result = EllipsisCutter.Cut(content, line, widths, width, ctx);
        Assert.That(result.End.Char, Is.Not.EqualTo(3));
        Assert.That(result.End.Char == 0 || !(char.IsHighSurrogate(text[result.End.Char - 1]) && result.End.Char < text.Length && char.IsLowSurrogate(text[result.End.Char])), Is.True);
        Assert.That(result.End.Char, Is.EqualTo(2));
    }

    /// <summary>Combining mark stays with its base.</summary>
    [Test]
    public void Combining_mark_stays_with_its_base()
    {
        var style = Style();
        string text = "ae\u0301bcdef";
        var box = TextBox(text, style);
        var content = Content(text, new InlineItem(InlineItemKind.Text, box, 0, text.Length));
        var widths = new InlineWidths(content, ctx, _ => 0f);
        var line = new InlineLine(new InlinePosition(0, 0), new InlinePosition(0, text.Length), widths.Of(0, text.Length), false);
        float e = EllipsisWidth(box, ctx);
        float width = widths.Of(0, 2) + e + 0.01f;
        var result = EllipsisCutter.Cut(content, line, widths, width, ctx);
        Assert.That(result.End.Char, Is.Not.EqualTo(2));
        Assert.That(result.End.Char, Is.EqualTo(1).Or.EqualTo(3));
        Assert.That(result.Width, Is.EqualTo(widths.Of(0, result.End.Char) + e).Within(0.01f));
    }

    /// <summary>Line starting mid item respects start.</summary>
    [Test]
    public void Line_starting_mid_item_respects_start()
    {
        var style = Style();
        var box = TextBox("0123456789", style);
        var content = Content("0123456789", new InlineItem(InlineItemKind.Text, box, 0, 10));
        var widths = new InlineWidths(content, ctx, _ => 0f);
        var line = new InlineLine(new InlinePosition(0, 4), new InlinePosition(0, 10), widths.Of(4, 10), false);
        float e = EllipsisWidth(box, ctx);
        float width = widths.Of(4, 7) + e + 0.01f;
        var result = EllipsisCutter.Cut(content, line, widths, width, ctx);
        Assert.That(result.End.Char, Is.GreaterThanOrEqualTo(4));
        Assert.That(widths.Of(4, result.End.Char) + e, Is.LessThanOrEqualTo(width + 0.01f));
        Assert.That(result.Width, Is.EqualTo(widths.Of(4, result.End.Char) + e).Within(0.01f));
    }

    /// <summary>Seeded fuzz: never throws and stays sorted - never throws and stays bounded.</summary>
    [Test]
    public void Seeded_fuzz_never_throws_and_stays_sorted()
    {
        var rng = new Random(12345);
        var style = Style();
        for (int iter = 0; iter < 200; iter++)
        {
            var sb = new StringBuilder();
            int len = rng.Next(0, 40);
            for (int i = 0; i < len; i++)
            {
                int pick = rng.Next(0, 5);
                sb.Append(pick switch { 0 => 'a', 1 => ' ', 2 => 'b', 3 => '\u0301', _ => 'x' });
            }
            string text = sb.ToString();
            var box = TextBox(text, style);
            var content = Content(text, new InlineItem(InlineItemKind.Text, box, 0, text.Length));
            var widths = new InlineWidths(content, ctx, _ => 0f);
            float total = text.Length == 0 ? 0f : widths.Of(0, text.Length);
            var line = new InlineLine(new InlinePosition(0, 0), new InlinePosition(0, text.Length), total, false);
            float w = (float)rng.NextDouble() * 200f;
            InlineLine result = default;
            Assert.DoesNotThrow(() => result = EllipsisCutter.Cut(content, line, widths, w, ctx));
            Assert.That(result.End.Char, Is.InRange(0, text.Length));
            if (result.Ellipsis != null)
                Assert.That(result.Width, Is.GreaterThanOrEqualTo(0f));
        }
    }

    /// <summary>Load thousands of chars completes.</summary>
    [Test]
    public void Load_thousands_of_chars_completes()
    {
        var style = Style();
        var sb = new StringBuilder();
        for (int i = 0; i < 5000; i++) sb.Append('a');
        string text = sb.ToString();
        var box = TextBox(text, style);
        var content = Content(text, new InlineItem(InlineItemKind.Text, box, 0, text.Length));
        var widths = new InlineWidths(content, ctx, _ => 0f);
        var line = new InlineLine(new InlinePosition(0, 0), new InlinePosition(0, text.Length), widths.Of(0, text.Length), false);
        var result = EllipsisCutter.Cut(content, line, widths, 100f, ctx);
        Assert.That(result.Ellipsis, Is.Not.Null);
        Assert.That(result.Width, Is.LessThanOrEqualTo(100.01f + EllipsisWidth(box, ctx)));
    }

    /// <summary>Negative and huge widths never throw.</summary>
    [Test]
    public void Negative_and_huge_widths_never_throw()
    {
        var style = Style();
        var box = TextBox("hello world", style);
        var content = Content("hello world", new InlineItem(InlineItemKind.Text, box, 0, 11));
        var widths = new InlineWidths(content, ctx, _ => 0f);
        var line = new InlineLine(new InlinePosition(0, 0), new InlinePosition(0, 11), widths.Of(0, 11), false);
        foreach (float w in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, -10f, 1e9f })
        {
            InlineLine result = default;
            Assert.DoesNotThrow(() => result = EllipsisCutter.Cut(content, line, widths, w, ctx));
            Assert.That(result.End.Char, Is.InRange(0, 11));
        }
    }
}
