#nullable enable
namespace HtmlUi.Text;

/// <summary>A resolved family list; per-codepoint fallback picks the face that actually has the glyph.</summary>
public sealed class FontChain
{
    private readonly FontFace[] faces;

    /// <summary>Builds a stack; the first face is the primary and supplies the normal line height.</summary>
    internal FontChain(FontFace[] faces)
    {
        this.faces = faces;
        Primary = faces[0];
        NormalLineHeight = Primary.Ascender - Primary.Descender + Primary.LineGap;
    }

    /// <summary>First (most preferred) face of the stack.</summary>
    public FontFace Primary { get; }

    /// <summary>Line height multiplier from the primary face metrics.</summary>
    public float NormalLineHeight { get; }

    /// <summary>The first face that has the code point, and its glyph there. Without one, glyph 0 of the primary face stands for it.</summary>
    public (FontFace Face, int Glyph) Find(int codePoint)
    {
        foreach (FontFace face in faces)
            if (face.GlyphIndex(codePoint) is not 0 and var glyph) return (face, glyph);
        return (Primary, 0);
    }
}
