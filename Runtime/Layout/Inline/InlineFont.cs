#nullable enable
using System;
using HtmlUi.Css;
using HtmlUi.Text;

namespace HtmlUi.Layout;

/// <summary>Font and vertical metrics in px for one style; the rounding is that of browsers, so that lines get whole heights.</summary>
internal readonly record struct InlineFont(FontChain? Stack, float Size, float Ascent, float Descent, float LineHeight)
{
    private const float FallbackAscent = 0.8f;
    private const float FallbackDescent = 0.2f;

    /// <summary>From the top of the line box of this font down to its baseline.</summary>
    public float Above => Ascent + (LineHeight - Ascent - Descent) / 2f;

    /// <summary>From the baseline down to the bottom of the line box of this font.</summary>
    public float Below => LineHeight - Above;

    /// <summary>Height of a small x; fonts without the value use half the size, as CSS says.</summary>
    public float XHeight => Size * 0.5f;

    /// <summary>Resolves a style to font metrics in whole px, with fixed fallbacks when no font matches.</summary>
    public static InlineFont Of(ComputedStyle style, LayoutContext context)
    {
        float size = BoxSizer.NonNegative(style.FontSize);
        var stack = context.Fonts?.Match(style.FontFamily, style.FontWeight, style.Italic);
        float ascent = MathF.Round((stack?.Primary.Ascender ?? FallbackAscent) * size);
        float descent = MathF.Round((-stack?.Primary.Descender ?? FallbackDescent) * size);
        float gap = MathF.Round((stack?.Primary.LineGap ?? 0f) * size);
        float height = style.LineHeight is { } own ? BoxSizer.NonNegative(own) : ascent + descent + gap;
        return new(stack, size, ascent, descent, height);
    }

    /// <summary>Shapes part of a text with the spacing of a style.</summary>
    public ShapedText Shape(string text, int start, int length, ComputedStyle style, float extraWordSpacing = 0f)
        => TextShaper.Shape(text, start, length, Stack, Size, BoxSizer.Finite(style.LetterSpacing),
            BoxSizer.Finite(style.WordSpacing) + extraWordSpacing, style.TabularNums);
}
