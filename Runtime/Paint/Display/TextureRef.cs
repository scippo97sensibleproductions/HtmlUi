#nullable enable

namespace HtmlUi.Paint;

/// <summary>Identifies a batch texture by kind plus id or address; equality drives DisplayList batch merging.</summary>
public readonly record struct TextureRef(TextureKind Kind, int Id, string? Address, bool Pixelated, bool Repeat)
{
    /// <summary>No texture: solid colour from the vertex.</summary>
    public static TextureRef None => new(TextureKind.None, 0, null, false, false);

    /// <summary>A glyph atlas page.</summary>
    public static TextureRef GlyphPage(int page) => new(TextureKind.GlyphPage, page, null, false, false);

    /// <summary>A baked texture (gradient/mask) by cache id, optionally repeating.</summary>
    public static TextureRef Baked(int id, bool repeat) => new(TextureKind.Baked, id, null, false, repeat);

    /// <summary>What was drawn into a layer of the same frame, see <see cref="DrawBatch.Layer"/>.</summary>
    public static TextureRef Layer(int layer) => new(TextureKind.Layer, layer, null, false, false);

    /// <summary>A page image by address, optionally pixelated or repeating.</summary>
    public static TextureRef Image(string address, bool pixelated, bool repeat) => new(TextureKind.Image, 0, address, pixelated, repeat);
}
