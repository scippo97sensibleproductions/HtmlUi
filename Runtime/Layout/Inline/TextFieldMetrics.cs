#nullable enable
using System;
using HtmlUi.Dom;
using HtmlUi.Text;

namespace HtmlUi.Layout;

/// <summary>Relates positions in the value of a text field to places in its box, in px from the border box before scrolling.</summary>
public static class TextFieldMetrics
{
    /// <summary>The left edge of the character at an index; the end of the text for one past the last.</summary>
    public static float XOf(LayoutBox field, int index)
    {
        ArgumentNullException.ThrowIfNull(field);
        float end = field.Border.Left + field.Padding.Left;
        if (ShowsValue(field))
        {
            foreach (var fragment in field.FragmentList)
            {
                foreach (var glyph in fragment.Shaped.Glyphs)
                    if (glyph.Cluster >= index) return fragment.X + glyph.X;
                end = fragment.X + fragment.Shaped.Width;
            }
        }
        return end;
    }

    /// <summary>The gap between two characters that is nearest to a place, on the line nearest to y (single-line fields ignore y).</summary>
    public static int IndexAt(LayoutBox field, float x, float y = 0f)
    {
        ArgumentNullException.ThrowIfNull(field);
        if (!ShowsValue(field)) return 0;
        bool multiline = field.FragmentList.Count > 1;
        foreach (var fragment in field.FragmentList)
        {
            if (multiline && y > fragment.Top + fragment.Height) continue;
            foreach (var glyph in fragment.Shaped.Glyphs)
                if (x < fragment.X + glyph.X + glyph.Advance / 2f) return glyph.Cluster;
            if (multiline && fragment.Shaped.Glyphs.Length > 0)
            {
                ShapedGlyph last = fragment.Shaped.Glyphs[^1];
                int end = last.Cluster + GlyphLength(field, last);
                string value = ValueOf(field);
                if (end < value.Length && value[end] == '\n') end++;
                return end;
            }
            return ValueOf(field).Length;
        }
        return ValueOf(field).Length;
    }

    private static int GlyphLength(LayoutBox field, ShapedGlyph glyph)
    {
        string value = ValueOf(field);
        int next = field.FragmentList.Count > 0 ? NextCluster(field, glyph) : value.Length;
        return Math.Max(0, Math.Min(next, value.Length) - glyph.Cluster);
    }

    private static int NextCluster(LayoutBox field, ShapedGlyph glyph)
    {
        bool past = false;
        foreach (var other in field.FragmentList)
        {
            foreach (var g in other.Shaped.Glyphs)
            {
                if (past) return g.Cluster;
                if (g.Cluster == glyph.Cluster && ReferenceEquals(g.Face, glyph.Face)) past = true;
            }
        }
        return ValueOf(field).Length;
    }

    /// <summary>Top and height of the line holding an index, for caret scrolling; the first line without text.</summary>
    public static (float Top, float Height) LineOfCaret(LayoutBox field, int index)
    {
        ArgumentNullException.ThrowIfNull(field);
        foreach (var fragment in field.FragmentList)
        {
            int last = fragment.Shaped.Glyphs.Length > 0 ? fragment.Shaped.Glyphs[^1].Cluster + GlyphLength(field, fragment.Shaped.Glyphs[^1]) : fragment.Shaped.Glyphs.Length;
            if (index <= last) return (fragment.Top, fragment.Height);
        }
        return LineOf(field);
    }

    /// <summary>Top and height of the line of text; without text, a line of the font size in the middle.</summary>
    public static (float Top, float Height) LineOf(LayoutBox field)
    {
        ArgumentNullException.ThrowIfNull(field);
        if (field.FragmentList.Count > 0) return (field.FragmentList[0].Top, field.FragmentList[0].Height);
        float top = field.Border.Top + field.Padding.Top, space = field.Height - top - field.Padding.Bottom - field.Border.Bottom;
        float height = Math.Min(field.Style.FontSize * 1.2f, Math.Max(space, 0f));
        return (top + (space - height) / 2f, height);
    }

    private static bool ShowsValue(LayoutBox field) => ValueOf(field).Length > 0;

    private static string ValueOf(LayoutBox field)
    {
        var element = field.Element;
        if (element != null && FormControls.IsTextArea(element)) return FormControls.TextAreaValue(element);
        return element?.GetAttribute("value") ?? "";
    }
}
