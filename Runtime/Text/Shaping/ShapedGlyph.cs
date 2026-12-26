#nullable enable
namespace HtmlUi.Text;

/// <summary>One shaped glyph with its pen position in CSS px relative to the fragment origin.</summary>
public struct ShapedGlyph
{
    public FontFace Face;
    public int Glyph;
    public float X;
    public float Advance;
    public int Cluster;
}
