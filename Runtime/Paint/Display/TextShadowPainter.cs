#nullable enable
using System;
using System.Collections.Immutable;
using HtmlUi.Css;
using HtmlUi.Text;

namespace HtmlUi.Paint;

/// <summary>
/// One blurred text shadow, drawn as a baked mask with the colour of the shadow. It decides how fine the mask is:
/// a large blur has no detail, so it gets few texels and is stretched. That also bounds the memory of a wide glow.
/// </summary>
internal static class TextShadowPainter
{
    /// <summary>A blur below this many device px (sigma) looks sharp and is drawn as normal glyphs.</summary>
    private const float SharpSigma = 0.1f;

    /// <summary>Sigma in texels from which a mask is not made finer. Stretching such a blur is invisible in 8 bits.</summary>
    private const float EnoughSigma = 4f;

    /// <summary>Largest mask in texels (4 MB). Only huge letters with a small blur would need more.</summary>
    private const float MaxTexels = 1024f * 1024f;

    /// <summary>True when a shadow is blurred enough to be seen as blurred.</summary>
    public static bool IsBlurred(Shadow shadow, float devicePerCss)
        => float.IsFinite(shadow.Blur) && shadow.Blur * 0.5f * devicePerCss >= SharpSigma;

    /// <summary>Paints the shadow of glyphs whose pen starts at an origin in CSS px.</summary>
    /// <param name="pixelSize">Size at which the glyphs themselves are drawn, in device px.</param>
    public static void Paint(QuadEmitter emit, in PaintStep step, BakedTextureCache baked, ImmutableArray<ShapedGlyph> glyphs,
        Shadow shadow, Color4 color, float originX, float originY, float fontSize, float pixelSize)
    {
        float sigma = shadow.Blur * 0.5f;
        // Quarter steps, as in the glyph atlas, so a growing text does not bake every frame.
        float device = Math.Max(MathF.Round(pixelSize * 4f), 1f) * 0.25f / fontSize;
        float density = Math.Min(Math.Min(device, EnoughSigma / sigma), DensityLimit(glyphs, fontSize, sigma));
        if (!float.IsFinite(density) || density <= 0f) return;
        float phase = 0f;
        if (step.World.IsPureTranslation)
        {
            // The same places as the glyphs get, so the shadow does not move against its text.
            var (worldX, worldY) = step.World.TransformPoint(originX, originY);
            float deviceX = worldX * emit.Scale, deviceY = worldY * emit.Scale;
            float quarter = MathF.Round(deviceX * 4f) / 4f;
            originX += (quarter - deviceX) / emit.Scale;
            originY += (MathF.Round(deviceY) - deviceY) / emit.Scale;
            if (density == device) phase = quarter - MathF.Floor(quarter);
        }
        var mask = baked.GetOrBake(new TextShadowRequest(glyphs, fontSize, density, sigma * density, phase));
        if (mask.Width <= 0 || mask.Height <= 0) return;
        emit.Emit(new QuadShape
        {
            X = originX + (mask.Left - phase) / density, Y = originY + mask.Top / density,
            W = mask.Width / density, H = mask.Height / density,
            Mode = PaintMode.Texture, Color = color, Texture = TextureRef.Baked(mask.Id, repeat: false), U1 = 1f, V1 = 1f,
        }, step);
    }

    /// <summary>Texels per CSS px at which the mask reaches the largest size allowed.</summary>
    private static float DensityLimit(ImmutableArray<ShapedGlyph> glyphs, float fontSize, float sigma)
    {
        float from = float.PositiveInfinity, to = float.NegativeInfinity;
        foreach (var glyph in glyphs)
        {
            from = Math.Min(from, glyph.X);
            to = Math.Max(to, glyph.X + glyph.Advance);
        }
        float width = to - from + fontSize + 6f * sigma;
        float height = 2f * fontSize + 6f * sigma;
        return Math.Min(MathF.Sqrt(MaxTexels / (width * height)), TextShadowBaker.MaxSide / Math.Max(width, height));
    }
}
