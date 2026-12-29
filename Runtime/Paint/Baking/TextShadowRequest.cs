#nullable enable
using System;
using System.Collections.Immutable;
using HtmlUi.Text;

namespace HtmlUi.Paint;

/// <summary>
/// One blurred text shadow a painter asks for: the glyphs of a fragment and how finely they are drawn. The place and
/// the colour are left out, so moving, recolouring or fading a shadow never bakes it again.
/// </summary>
/// <param name="Glyphs">Shaped glyphs with positions in CSS px; compared by content, because a new layout shapes the same text again.</param>
/// <param name="FontSize">Font size in CSS px.</param>
/// <param name="Density">Texels per CSS px; far fewer than device pixels when the blur is large.</param>
/// <param name="Sigma">Gaussian sigma in texels.</param>
/// <param name="Phase">Part of a texel the glyphs are shifted right.</param>
internal readonly record struct TextShadowRequest(ImmutableArray<ShapedGlyph> Glyphs, float FontSize, float Density, float Sigma, float Phase)
{
    /// <summary>Compares every glyph; a hash or a count alone would show the shadow of another text.</summary>
    public bool Equals(TextShadowRequest other)
    {
        if (FontSize != other.FontSize || Density != other.Density || Sigma != other.Sigma || Phase != other.Phase) return false;
        if (Glyphs == other.Glyphs) return true;
        if (Glyphs.Length != other.Glyphs.Length) return false;
        for (int i = 0; i < Glyphs.Length; i++)
        {
            var (a, b) = (Glyphs[i], other.Glyphs[i]);
            if (a.Glyph != b.Glyph || a.X != b.X || !ReferenceEquals(a.Face, b.Face)) return false;
        }
        return true;
    }

    /// <summary>Hash over the same content as <see cref="Equals(TextShadowRequest)"/>.</summary>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(FontSize);
        hash.Add(Density);
        hash.Add(Sigma);
        hash.Add(Phase);
        foreach (var glyph in Glyphs)
        {
            hash.Add(glyph.Glyph);
            hash.Add(glyph.X);
        }
        return hash.ToHashCode();
    }
}
