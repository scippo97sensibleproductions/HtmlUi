#nullable enable
using System.Collections.Immutable;
using System;
using HtmlUi.Css;
using HtmlUi.Layout;
using HtmlUi.Text;

namespace HtmlUi.Paint;

/// <summary>
/// Text fragments: shadows first (last shadow first), then glyphs, then decorations. Pure
/// translations snap to quarter px in x and whole px in y so texels map 1:1; other transforms
/// keep the exact matrix and let bilinear filtering work.
/// </summary>
internal static class TextPainter
{
    private const float MinGlyphPixel = 1f;
    private const float MaxGlyphPixel = 4096f;

    /// <summary>Letters of a line count as one shape in a fading group. Moved together by more than this part of the font size they do overlap.</summary>
    private const float OverlappingLetters = 0.05f;

    /// <summary>Paints every fragment of a box.</summary>
    public static void Paint(QuadEmitter emit, in PaintStep step,
        PaintContext context)
    {
        var (box, _, world, opacity, _, _) = step;
        if (box.Fragments.Count == 0) return;
        if (context.Atlas is null) return;
        for (int fi = 0; fi < box.Fragments.Count; fi++)
        {
            var frag = box.Fragments[fi];
            if (frag is null || frag.Shaped is null || frag.Style is null) continue;
            PaintFragment(emit, step, frag, world, opacity, context);
        }
    }

    private static void PaintFragment(QuadEmitter emit, in PaintStep step, TextFragment frag, Affine2D world,
        float opacity, PaintContext context)
    {
        var style = frag.Style;
        if (style.Visibility == Visibility.Hidden) return;
        var glyphs = frag.Shaped.Glyphs;
        if (glyphs.IsDefaultOrEmpty) return;
        float fontSize = BoxTransforms.Clean(style.FontSize);
        if (fontSize <= 0f) return;
        float uniform = world.UniformScale;
        float denom = emit.Scale * (uniform > 0f ? uniform : 1f);
        float desired = fontSize * denom;
        if (!float.IsFinite(desired) || desired <= 0f) return;
        float pixelSize = Math.Clamp(desired, MinGlyphPixel, MaxGlyphPixel);
        bool pureTranslation = world.IsPureTranslation;
        float baseX = BoxTransforms.Clean(frag.X);
        float baseline = BoxTransforms.Clean(frag.BaselineY);
        if (emit.Groups.IsActive && style.LetterSpacing < fontSize * -OverlappingLetters) emit.Groups.AddOverlap();
        PaintTextShadows(emit, step, style, glyphs, world, context, pixelSize, pureTranslation, denom,
            baseX, baseline, opacity, fontSize);
        var color = BoxGeometry.WithOpacity(style.Color, opacity);
        if (color.A > 0f)
        {
            PaintGlyphs(emit, step, glyphs, world, context, pixelSize, pureTranslation,
                baseX, baseline, color, emit.Scale, denom, fontSize);
        }
        PaintDecorations(emit, step, style, frag, world, opacity);
    }

    private static void PaintTextShadows(QuadEmitter emit, in PaintStep step, ComputedStyle style, ImmutableArray<ShapedGlyph> glyphs,
        Affine2D world, PaintContext context, float pixelSize, bool pureTranslation, float denom,
        float baseX, float baseline, float opacity, float fontSize)
    {
        var shadows = style.TextShadows;
        if (shadows.Length == 0) return;
        for (int si = shadows.Length - 1; si >= 0; si--)
        {
            var sh = shadows[si];
            if (sh is null) continue;
            var sc = BoxGeometry.WithOpacity(sh.Color, opacity);
            if (sc.A <= 0f) continue;
            float dx = BoxTransforms.Clean(sh.OffsetX);
            float dy = BoxTransforms.Clean(sh.OffsetY);
            if (context.Baked is { } baked && TextShadowPainter.IsBlurred(sh, denom))
            {
                TextShadowPainter.Paint(emit, step, baked, glyphs, sh, sc, baseX + dx, baseline + dy, fontSize, pixelSize);
                continue;
            }
            PaintGlyphs(emit, step, glyphs, world, context, pixelSize, pureTranslation,
                baseX + dx, baseline + dy, sc, emit.Scale, denom, fontSize);
        }
    }

    private static void PaintGlyphs(QuadEmitter emit, in PaintStep step, ImmutableArray<ShapedGlyph> glyphs, Affine2D world,
        PaintContext context, float pixelSize, bool pureTranslation, float originX, float originY,
        Color4 color, float scale, float denom, float fontSize)
    {
        if (context.Atlas is not { } atlas) return;
        emit.BeginShape();
        foreach (var g in glyphs)
        {
            if (g.Face is null) continue;
            PaintGlyph(emit, step, g, world, atlas, pixelSize, pureTranslation, originX, originY,
                color, scale, denom, fontSize);
        }
        emit.EndShape();
    }

    private static void PaintGlyph(QuadEmitter emit, in PaintStep step, ShapedGlyph g, Affine2D world,
        GlyphAtlas atlas, float pixelSize, bool pureTranslation, float originX, float originY,
        Color4 color, float scale, float denom, float fontSize)
    {
        float penLocalX = originX + BoxTransforms.Clean(g.X);
        float penLocalY = originY;
        int subpixel = 0;
        float phaseDev = 0f;
        float snapX = penLocalX;
        float snapY = penLocalY;
        if (pureTranslation)
        {
            var (wx, wy) = world.TransformPoint(penLocalX, penLocalY);
            float devX = wx * scale;
            float devY = wy * scale;
            float quarter = MathF.Round(devX * 4f) / 4f;
            float whole = MathF.Round(devY);
            phaseDev = quarter - MathF.Floor(quarter);
            subpixel = ((int)MathF.Round(phaseDev * 4f)) & 3;
            snapX = penLocalX + (quarter - devX) / scale;
            snapY = penLocalY + (whole - devY) / scale;
        }
        if (!atlas.TryGet(g.Face, g.Glyph, pixelSize, subpixel, out var ag)) return;
        if (ag.Width <= 0 || ag.Height <= 0) return;
        float used = pixelSize;
        float ratio = fontSize > 0f ? used / fontSize : denom;
        float invRatio = ratio > 0f && float.IsFinite(ratio) ? 1f / ratio : 1f / denom;
        float gw = ag.Width * invRatio;
        float gh = ag.Height * invRatio;
        float leftCss = (ag.Left - phaseDev) * invRatio;
        float topCss = ag.Top * invRatio;
        float quadX = snapX + leftCss;
        float quadY = snapY + topCss;
        float pageW = GlyphAtlas.PageSize;
        var shape = new QuadShape
        {
            X = quadX,
            Y = quadY,
            W = gw,
            H = gh,
            Mode = PaintMode.Glyph,
            Color = color,
            Texture = TextureRef.GlyphPage(ag.Page),
            U0 = ag.X / pageW,
            V0 = ag.Y / pageW,
            U1 = (ag.X + ag.Width) / pageW,
            V1 = (ag.Y + ag.Height) / pageW,
        };
        emit.Emit(shape, step);
    }

    private static void PaintDecorations(QuadEmitter emit, in PaintStep step, ComputedStyle style, TextFragment frag,
        Affine2D world, float opacity)
    {
        if (!style.Underline && !style.LineThrough) return;
        float fontSize = BoxTransforms.Clean(style.FontSize);
        if (fontSize <= 0f) return;
        float thickness = MathF.Max(1f, fontSize / 14f);
        float width = BoxTransforms.Clean(frag.Width);
        if (width <= 0f) width = frag.Shaped.Width;
        if (!float.IsFinite(width) || width <= 0f) return;
        float x = BoxTransforms.Clean(frag.X);
        float baseline = BoxTransforms.Clean(frag.BaselineY);
        var color = BoxGeometry.WithOpacity(style.Color, opacity);
        if (color.A <= 0f) return;
        if (style.Underline) PaintDecorationBar(emit, step, x, baseline + MathF.Max(thickness, fontSize * 0.08f), width, thickness, color);
        if (style.LineThrough) PaintDecorationBar(emit, step, x, baseline - fontSize * 0.3f, width, thickness, color);
    }

    private static void PaintDecorationBar(QuadEmitter emit, in PaintStep step, float x, float y, float width,
        float thickness, Color4 color)
    {
        var shape = new QuadShape
        {
            X = x, Y = y, W = width, H = thickness,
            Mode = PaintMode.Solid, Color = color, Texture = TextureRef.None, U1 = 1f, V1 = 1f,
        };
        emit.Emit(shape, step);
    }
}
