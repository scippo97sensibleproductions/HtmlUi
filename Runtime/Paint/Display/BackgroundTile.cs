#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>
/// One background tile before baking: its CSS size, its origin inside the padding box, and whether
/// it repeats. Pure and unit tested; the painter only consumes it.
/// </summary>
internal readonly record struct BackgroundTile(float TileW, float TileH, float OriginX, float OriginY, bool RepeatX, bool RepeatY)
{
    /// <summary>Tolerance in CSS px for "the tile covers the area" and "the tile sits at the origin" tests.</summary>
    internal const float Epsilon = 0.5f;

    /// <summary>
    /// Derives the tile for one layer from the shared area. Null natural size means a gradient, whose
    /// auto size is the padding box; an image tile needs its natural size, unknown images report false.
    /// </summary>
    public static bool TryCreate(BackgroundLayer layer, in BackgroundArea area,
        (float W, float H)? naturalSize, out BackgroundTile tile)
    {
        bool isGradient = naturalSize is null;
        float natW = naturalSize?.W ?? 0f;
        float natH = naturalSize?.H ?? 0f;
        var (tileW, tileH) = TileSize(layer, area, natW, natH, isGradient);
        if (tileW <= 0f || tileH <= 0f || !float.IsFinite(tileW) || !float.IsFinite(tileH))
        {
            tile = default;
            return false;
        }
        float posX = ResolvePosition(layer.PositionX, area.PadWidth, tileW);
        float posY = ResolvePosition(layer.PositionY, area.PadHeight, tileH);
        tile = new BackgroundTile(tileW, tileH, area.PadX + posX, area.PadY + posY,
            layer.RepeatX == BackgroundRepeat.Repeat, layer.RepeatY == BackgroundRepeat.Repeat);
        return true;
    }

    /// <summary>True when the tile sits offset from the padding-box origin, so it cannot be baked as the whole area.</summary>
    public bool IsOffset(in BackgroundArea area) =>
        OriginX - area.PadX != 0f || OriginY - area.PadY != 0f;

    /// <summary>
    /// True when a repeating texture is required: the layer repeats and the tile does not already cover
    /// the border box from the origin. This is the one place that decides it, for gradients and images alike.
    /// </summary>
    public bool NeedsRepeatTexture(in BackgroundArea area) =>
        (RepeatX || RepeatY)
        && (TileW < area.Width - Epsilon || TileH < area.Height - Epsilon || IsOffset(area));

    /// <summary>
    /// Tile size in CSS px. Auto is the natural size for images and the padding box for gradients;
    /// one explicit axis keeps the aspect ratio when a natural size is known.
    /// </summary>
    private static (float W, float H) TileSize(BackgroundLayer layer, in BackgroundArea area,
        float natW, float natH, bool isGradient)
    {
        float autoW = isGradient ? area.PadWidth : natW;
        float autoH = isGradient ? area.PadHeight : natH;
        if (!isGradient && (natW <= 0f || natH <= 0f)) return (0f, 0f);
        return layer.SizeMode switch
        {
            BackgroundSizeMode.Explicit => ExplicitSize(layer, area, autoW, autoH, natW, natH),
            BackgroundSizeMode.Cover => CoverSize(area.PadWidth, area.PadHeight, natW, natH, cover: true),
            BackgroundSizeMode.Contain => CoverSize(area.PadWidth, area.PadHeight, natW, natH, cover: false),
            _ => (autoW, autoH),
        };
    }

    private static (float W, float H) ExplicitSize(BackgroundLayer layer, in BackgroundArea area,
        float autoW, float autoH, float natW, float natH)
    {
        float sx = ResolveSize(layer.SizeX, area.PadWidth, autoW);
        float sy = ResolveSize(layer.SizeY, area.PadHeight, autoH);
        if (natW > 0f && natH > 0f)
        {
            bool xAuto = IsAutoSize(layer.SizeX, area.PadWidth);
            bool yAuto = IsAutoSize(layer.SizeY, area.PadHeight);
            if (xAuto && !yAuto && sy > 0f) sx = sy * natW / natH;
            else if (yAuto && !xAuto && sx > 0f) sy = sx * natH / natW;
        }
        return (BoxTransforms.CleanSize(sx), BoxTransforms.CleanSize(sy));
    }

    /// <summary>True when a size axis is auto or resolves to nothing.</summary>
    private static bool IsAutoSize(Length len, float basis) =>
        len.Kind != LengthKind.Value || len.Resolve(basis, 0f) <= 0f;

    /// <summary>cover/contain scale of the natural size into the padding box.</summary>
    private static (float W, float H) CoverSize(float padW, float padH, float natW, float natH, bool cover)
    {
        if (natW <= 0f || natH <= 0f) return (padW, padH);
        float s = cover ? Math.Max(padW / natW, padH / natH) : Math.Min(padW / natW, padH / natH);
        return (natW * s, natH * s);
    }

    /// <summary>Explicit size against a basis, or the fallback for keywords/absurd values.</summary>
    private static float ResolveSize(Length len, float basis, float fallback)
    {
        float v = len.Kind == LengthKind.Value ? len.Resolve(basis, fallback) : fallback;
        return float.IsFinite(v) ? v : fallback;
    }

    /// <summary>
    /// Position inside the padding box. Percentages use (padding box - tile); px/calc resolve
    /// directly. Non-value lengths are 0.
    /// </summary>
    public static float ResolvePosition(Length len, float boxExtent, float tileExtent)
    {
        if (len.Kind != LengthKind.Value) return 0f;
        float v = len.Px + len.Percent / 100f * (boxExtent - tileExtent);
        return float.IsFinite(v) ? v : 0f;
    }
}
