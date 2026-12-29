#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>
/// Every decision about baked background textures: device sizes, the size limit, rounding tiles to
/// whole device pixels, and what goes into the cache. No drawing happens here, so the painter only
/// walks layers and emits quads. Colours are baked without the step opacity (the quad carries it),
/// so fading a masked colour never rebakes.
/// </summary>
internal readonly struct BackgroundBaker
{
    /// <summary>Maximum device pixels per tile side so pathological tiles stay bounded.</summary>
    public const float MaxTileDevice = 4096f;

    private readonly PaintContext context;
    private readonly float scale;

    /// <summary>Binds the baker to one paint context; the scale is sanitised once here.</summary>
    public BackgroundBaker(PaintContext context)
    {
        this.context = context;
        scale = SanitizedScale(context);
    }

    /// <summary>Device scale for this context, with damaged values replaced by 1.</summary>
    public float Scale => scale;

    /// <summary>Bakes a colour cut by a mask at the size of the border box, without the step opacity, so two opacities share one texture.</summary>
    public bool TryMaskedColour(Color4 colour, GradientImage mask, in BackgroundArea area, out int id)
        => TryMasked(new LinearGradient
        {
            AngleDeg = 90f,
            Stops = [new GradientStop(colour, Length.FromPercent(0f)), new GradientStop(colour, Length.FromPercent(100f))],
        }, mask, area, null, out id);

    /// <summary>Bakes a gradient layer with all its tiles, cut by a mask, at the size of the border box. The mask always covers that box.</summary>
    public bool TryMaskedGradient(GradientImage gradient, GradientImage mask, in BackgroundTile tile, in BackgroundArea area, out int id)
    {
        bool fillsArea = tile.OriginX == 0f && tile.OriginY == 0f && tile.TileW == area.Width && tile.TileH == area.Height;
        var (width, height) = RoundedTile(tile, scale);
        var place = new GradientTile(tile.OriginX * scale, tile.OriginY * scale, width * scale, height * scale, tile.RepeatX, tile.RepeatY);
        return TryMasked(gradient, mask, area, fillsArea ? null : place, out id);
    }

    /// <summary>
    /// Bakes one gradient layer. A tile smaller than the box, offset from the origin, or repeating
    /// bakes its own texture, so moving the position never rebakes; a whole-box tile bakes the
    /// padding box.
    /// </summary>
    public bool TryGradient(GradientImage gradient, in BackgroundTile tile, in BackgroundArea area, out int id)
    {
        id = 0;
        if (context.Baked is not { } baked) return false;
        (float tileW, float tileH) = RoundedTile(tile, scale);
        bool bakeAsTile = tileW * scale < area.Width * scale - 0.5f
            || tileH * scale < area.Height * scale - 0.5f
            || tile.IsOffset(area) || tile.RepeatX || tile.RepeatY;
        float bakeW = Math.Min(bakeAsTile ? Math.Max(MathF.Round(tileW * scale), 1f) : area.PadWidth * scale, MaxTileDevice);
        float bakeH = Math.Min(bakeAsTile ? Math.Max(MathF.Round(tileH * scale), 1f) : area.PadHeight * scale, MaxTileDevice);
        if (!IsSize(bakeW) || !IsSize(bakeH)) return false;
        id = baked.GetOrBake(new BakeRequest(gradient, null, bakeW, bakeH, scale, bakeAsTile));
        return true;
    }

    /// <summary>Bakes a gradient as a picture of the given CSS size, for a border image.</summary>
    public bool TryPicture(GradientImage gradient, float width, float height, out int id)
    {
        id = 0;
        width = Math.Min(width * scale, MaxTileDevice);
        height = Math.Min(height * scale, MaxTileDevice);
        if (context.Baked is not { } baked || !IsSize(width) || !IsSize(height)) return false;
        id = baked.GetOrBake(new BakeRequest(gradient, null, width, height, scale, false));
        return true;
    }

    /// <summary>Rounds a CSS tile size to whole device pixels so texels land on pixel centres.</summary>
    public static (float Width, float Height) RoundedTile(in BackgroundTile tile, float scale)
    {
        float s = float.IsFinite(scale) && scale > 0f ? scale : 1f;
        return (RoundedCss(tile.TileW, s), RoundedCss(tile.TileH, s));
    }

    /// <summary>Bakes a masked gradient at border-box device size (the mask cuts colour and gradients alike).</summary>
    private bool TryMasked(GradientImage image, GradientImage mask, in BackgroundArea area, GradientTile? tile, out int id)
    {
        id = 0;
        float width = Math.Min(area.Width * scale, MaxTileDevice), height = Math.Min(area.Height * scale, MaxTileDevice);
        if (context.Baked is not { } baked || !IsSize(width) || !IsSize(height)) return false;
        id = baked.GetOrBake(new BakeRequest(image, mask, width, height, scale, false, tile));
        return true;
    }

    /// <summary>True for a usable device size.</summary>
    private static bool IsSize(float value) => value > 0f && float.IsFinite(value);

    /// <summary>CSS size whose device size is a whole number of pixels.</summary>
    private static float RoundedCss(float tileCss, float scale)
    {
        float dev = tileCss * scale;
        if (!float.IsFinite(dev) || dev <= 0f) return tileCss;
        float roundedDev = Math.Max(MathF.Round(dev), 1f);
        float roundedCss = roundedDev / scale;
        if (float.IsFinite(roundedCss) && roundedCss > 0f) return roundedCss;
        // A huge finite device size overflowed the float division; keep a finite CSS value.
        return tileCss > 0f ? tileCss : 0f;
    }

    /// <summary>Scale, or 1 when missing/non-finite.</summary>
    private static float SanitizedScale(PaintContext context)
    {
        float s = context.Scale;
        return float.IsFinite(s) && s > 0f ? s : 1f;
    }
}
