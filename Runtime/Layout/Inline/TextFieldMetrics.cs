#nullable enable
using System;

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

    /// <summary>The gap between two characters that is nearest to a place.</summary>
    public static int IndexAt(LayoutBox field, float x)
    {
        ArgumentNullException.ThrowIfNull(field);
        if (!ShowsValue(field)) return 0;
        foreach (var fragment in field.FragmentList)
            foreach (var glyph in fragment.Shaped.Glyphs)
                if (x < fragment.X + glyph.X + glyph.Advance / 2f) return glyph.Cluster;
        return ValueOf(field).Length;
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

    private static string ValueOf(LayoutBox field) => field.Element?.GetAttribute("value") ?? "";
}
