#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Text;

/// <summary>Turns a text run into positioned glyphs; letter spacing applies after every character, matching browsers.</summary>
public static class TextShaper
{
    /// <summary>Shapes text[start..start+length] with the stack at the given size and spacing.</summary>
    public static ShapedText Shape(string text, int start, int length, FontChain? stack, float fontSize, float letterSpacing, float wordSpacing, bool tabularNums = false)
    {
        if (text is null || length <= 0 || stack is null) return Empty();
        start = Math.Clamp(start, 0, text.Length);
        int end = Math.Min(text.Length, start + length);
        if (end <= start) return Empty();

        List<ShapedGlyph> glyphs = [];
        Dictionary<FontFace, float>? digitWidths = tabularNums ? [] : null;
        float pen = 0f;
        FontFace? prevFace = null;
        int prevGlyph = 0;
        bool havePrev = false;

        int i = start;
        while (i < end)
        {
            int cp = Decode(text, i, end, out int charLen);
            if (!IsInvisible(cp))
            {
                var (face, glyph) = stack.Find(cp);
                float kern = havePrev && ReferenceEquals(prevFace, face) ? face.Kerning(prevGlyph, glyph) : 0f;
                pen += kern * fontSize;
                float advance = face.Advance(glyph) * fontSize;
                // Tabular numbers: every ASCII digit takes the widest digit advance of its face (there is no tnum feature yet).
                if (digitWidths != null && cp is >= '0' and <= '9')
                {
                    if (!digitWidths.TryGetValue(face, out float shared))
                    {
                        shared = advance;
                        for (char d = '1'; d <= '9'; d++)
                        {
                            var (digitFace, digitGlyph) = stack.Find(d);
                            if (ReferenceEquals(digitFace, face)) shared = Math.Max(shared, face.Advance(digitGlyph) * fontSize);
                        }
                        digitWidths[face] = shared;
                    }
                    advance = shared;
                }
                glyphs.Add(new ShapedGlyph(face, glyph, pen, advance, i));
                pen += advance;
                prevFace = face;
                prevGlyph = glyph;
                havePrev = true;
                pen += letterSpacing;
            }
            if (cp is 0x0020 or 0x00A0) pen += wordSpacing;
            i += charLen;
        }

        return glyphs.Count == 0
            ? Empty()
            : new ShapedText { Glyphs = [.. glyphs], Width = pen };
    }

    /// <summary>Reads one code point; unpaired surrogates become U+FFFD so bad text shapes as missing glyphs.</summary>
    private static int Decode(string text, int index, int end, out int charLength)
    {
        char c = text[index];
        if (char.IsHighSurrogate(c) && index + 1 < end && char.IsLowSurrogate(text[index + 1]))
        {
            charLength = 2;
            return char.ConvertToUtf32(c, text[index + 1]);
        }
        charLength = 1;
        return char.IsSurrogate(c) ? 0xFFFD : c;
    }

    /// <summary>Characters that shape to nothing: soft hyphen, ZWJ and variation selectors.</summary>
    private static bool IsInvisible(int cp) =>
        cp is 0x00AD or 0x200B or 0x200D or 0x2060 or 0xFEFF || cp is (>= 0xFE00 and <= 0xFE0F) || cp is (>= 0xE0100 and <= 0xE01EF);

    private static ShapedText Empty() => new() { Glyphs = [], Width = 0f };
}
