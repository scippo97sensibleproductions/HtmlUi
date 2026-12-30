#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>
/// Background colour and layers. Layers cover the border box with the border radii; the tile
/// origin is the padding box plus position. Gradient tiles bake through the cache, so moving the
/// position never rebakes. A mask covers the border box and cuts the colour and the gradient layers, not pictures.
/// This class only walks layers and emits quads; geometry lives in BackgroundArea, tile decisions
/// in BackgroundTile, and baked textures in BackgroundBaker.
/// </summary>
internal static class BackgroundPainter
{
    /// <summary>Paints background colour then layers back to front (list order reversed: last paints first).</summary>
    public static void Paint(QuadEmitter emit, in PaintStep step, PaintContext context)
        => Paint(emit, step, BackgroundArea.Of(step.Box), context);

    /// <summary>Paints the background of the box over another area than its own.</summary>
    public static void Paint(QuadEmitter emit, in PaintStep step, in BackgroundArea area, PaintContext context)
    {
        var (box, _, _, opacity, _, _) = step;
        var style = box.Style;
        if (area.IsEmpty) return;
        var baker = new BackgroundBaker(context);
        PaintColour(emit, step, style, area, opacity, baker);
        var layers = style.Backgrounds;
        if (layers.Length == 0 || area.HasNoPadding) return;
        var mask = FirstGradientMask(style);
        for (int i = layers.Length - 1; i >= 0; i--)
        {
            var layer = layers[i];
            if (layer?.Image is GradientImage grad)
            {
                PaintGradient(emit, step, layer, grad, mask, area, opacity, baker);
            }
            else if (layer?.Image is UrlImage url)
            {
                PaintUrl(emit, step, layer, url, area, opacity, context);
            }
        }
    }

    private static void PaintColour(QuadEmitter emit, in PaintStep step, ComputedStyle style,
        in BackgroundArea area, float opacity, BackgroundBaker baker)
    {
        var bg = BoxGeometry.WithOpacity(style.BackgroundColor, opacity);
        if (bg.A <= 0f) return;
        var mask = FirstGradientMask(style);
        // The baked colour carries no step opacity; the quad colour does, so fading never rebakes.
        if (mask is not null && baker.TryMaskedColour(style.BackgroundColor, mask, area, out int id))
        {
            EmitMasked(emit, step, area, opacity, id);
            return;
        }
        var solid = new QuadShape
        {
            X = 0f, Y = 0f, W = area.Width, H = area.Height, Radii = area.Radii, Mode = PaintMode.Solid,
            Color = bg, Texture = TextureRef.None, U1 = 1f, V1 = 1f,
        };
        emit.Emit(solid, step);
    }

    /// <summary>A masked bitmap covers the whole border box.</summary>
    private static void EmitMasked(QuadEmitter emit, in PaintStep step, in BackgroundArea area, float opacity, int id)
        => emit.Emit(new QuadShape
        {
            X = 0f, Y = 0f, W = area.Width, H = area.Height, Radii = area.Radii, Mode = PaintMode.Texture,
            Color = BoxGeometry.WithOpacity(Color4.White, opacity),
            Texture = TextureRef.Baked(id, repeat: false), U1 = 1f, V1 = 1f,
        }, step);

    /// <summary>First mask that is a gradient; picture masks do not cut backgrounds.</summary>
    private static GradientImage? FirstGradientMask(ComputedStyle style)
    {
        foreach (var m in style.Masks)
        {
            if (m?.Image is GradientImage g) return g;
        }
        return null;
    }

    private static void PaintGradient(QuadEmitter emit, in PaintStep step, BackgroundLayer layer,
        GradientImage grad, GradientImage? mask, in BackgroundArea area, float opacity, BackgroundBaker baker)
    {
        if (!BackgroundTile.TryCreate(layer, area, null, out var tile)) return;
        if (mask != null)
        {
            if (baker.TryMaskedGradient(grad, mask, tile, area, out int masked)) EmitMasked(emit, step, area, opacity, masked);
            return;
        }
        if (!baker.TryGradient(grad, tile, area, out int id)) return;
        var (tileW, tileH) = BackgroundBaker.RoundedTile(tile, baker.Scale);
        var texRef = TextureRef.Baked(id, tile.NeedsRepeatTexture(area));
        var color = BoxGeometry.WithOpacity(Color4.White, opacity);
        EmitLayer(emit, step, tile, tileW, tileH, area, color, texRef);
    }

    private static void PaintUrl(QuadEmitter emit, in PaintStep step, BackgroundLayer layer, UrlImage url,
        in BackgroundArea area, float opacity, PaintContext context)
    {
        if (string.IsNullOrEmpty(url.Address)) return;
        float natW = 0f, natH = 0f;
        if (context.Images is null
            || !context.Images.TryGetSize(url.Address, out natW, out natH)
            || natW <= 0f || natH <= 0f || !float.IsFinite(natW) || !float.IsFinite(natH)) return;
        if (!BackgroundTile.TryCreate(layer, area, (natW, natH), out var tile)) return;
        var texRef = TextureRef.Image(url.Address, step.Box.Style.ImagePixelated, tile.NeedsRepeatTexture(area));
        var color = BoxGeometry.WithOpacity(Color4.White, opacity);
        EmitLayer(emit, step, tile, tile.TileW, tile.TileH, area, color, texRef);
    }

    /// <summary>
    /// Emits the layer over the border box, cut to the tile on each axis that does not repeat.
    /// </summary>
    private static void EmitLayer(QuadEmitter emit, in PaintStep step, BackgroundTile tile, float tileW, float tileH,
        in BackgroundArea area, Color4 color, TextureRef texture)
    {
        float boxW = area.Width;
        float boxH = area.Height;
        float x0 = tile.RepeatX ? 0f : Math.Max(0f, tile.OriginX);
        float y0 = tile.RepeatY ? 0f : Math.Max(0f, tile.OriginY);
        float x1 = tile.RepeatX ? boxW : Math.Min(boxW, tile.OriginX + tileW);
        float y1 = tile.RepeatY ? boxH : Math.Min(boxH, tile.OriginY + tileH);
        float rw = x1 - x0;
        float rh = y1 - y0;
        if (rw <= 0f || rh <= 0f) return;
        var shape = new QuadShape
        {
            X = x0, Y = y0, W = rw, H = rh,
            BoxCx = boxW * 0.5f, BoxCy = boxH * 0.5f, BoxHx = boxW * 0.5f, BoxHy = boxH * 0.5f,
            Radii = area.Radii,
            Mode = PaintMode.Texture, Color = color, Texture = texture,
            U0 = (x0 - tile.OriginX) / tileW, V0 = (y0 - tile.OriginY) / tileH,
            U1 = (x1 - tile.OriginX) / tileW, V1 = (y1 - tile.OriginY) / tileH,
        };
        emit.Emit(shape, step);
    }
}
