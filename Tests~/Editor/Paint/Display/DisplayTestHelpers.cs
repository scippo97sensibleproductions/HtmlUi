using System;
using System.Collections.Generic;
using HtmlUi.Css;
using HtmlUi.Layout;
using HtmlUi.Paint;
using HtmlUi.Raster;
using HtmlUi.Text;

namespace HtmlUi.Tests.Paint.Display;

/// <summary>Helpers that hand-build layout boxes and render display lists for pixel checks.</summary>
internal static class DisplayTestHelpers
{
    /// <summary>Creates a box with a default style, positioned relative to its parent.</summary>
    public static LayoutBox Box(float x, float y, float w, float h, Action<ComputedStyle> style = null,
        LayoutBox parent = null)
    {
        var s = new ComputedStyle();
        style?.Invoke(s);
        var b = new LayoutBox
        {
            Kind = BoxKind.Element,
            Style = s,
            X = x, Y = y, Width = w, Height = h,
            Parent = parent,
            Border = new Edges<float>(
                Used(s.BorderStyle.Top, s.BorderWidth.Top), Used(s.BorderStyle.Right, s.BorderWidth.Right),
                Used(s.BorderStyle.Bottom, s.BorderWidth.Bottom), Used(s.BorderStyle.Left, s.BorderWidth.Left)),
        };
        parent?.ChildList.Add(b);
        return b;
    }

    /// <summary>What the cascade does: a side without a style has no width.</summary>
    private static float Used(BorderStyle style, float width) => style == BorderStyle.None ? 0f : BoxSizer.NonNegative(width);

    /// <summary>Builds a paint context at the given scale with inert services.</summary>
    public static PaintContext Context(float scale = 1f, GlyphAtlas atlas = null,
        BakedTextureCache baked = null, IImageMetrics images = null) => new PaintContext
    {
        Atlas = atlas ?? new GlyphAtlas(),
        Baked = baked ?? new BakedTextureCache(),
        Images = images ?? new FixedImages(),
        Scale = scale,
    };

    /// <summary>Builds and returns the display list for a box tree.</summary>
    public static DisplayList BuildList(LayoutBox root, PaintContext ctx)
    {
        var list = new DisplayList();
        new DisplayListBuilder().Build(PaintOrder.Of(root), ctx, list);
        return list;
    }

    /// <summary>Renders a display list onto a fresh image over white.</summary>
    public static RasterImage Render(DisplayList list, int w, int h, IRasterTextures textures = null)
    {
        var img = new RasterImage(w, h);
        SoftwareRasterizer.Render(list, textures, img, Color4.White);
        return img;
    }

    /// <summary>Renders a box tree and returns the image.</summary>
    public static RasterImage RenderBox(LayoutBox root, PaintContext ctx, int w, int h,
        IRasterTextures textures = null) => Render(BuildList(root, ctx), w, h, textures);

    /// <summary>Pixel at (x, y) as (R, G, B, A).</summary>
    public static (byte R, byte G, byte B, byte A) Px(RasterImage img, int x, int y) => img.GetPixel(x, y);

    /// <summary>Linear black-to-white gradient along the given angle.</summary>
    public static GradientImage Linear(float angle, Color4 from, Color4 to, bool repeating = false) =>
        new LinearGradient
        {
            AngleDeg = angle,
            Repeating = repeating,
            Stops =
            [
                new GradientStop(from, Length.FromPercent(0f)),
                new GradientStop(to, Length.FromPercent(100f)),
            ],
        };

    /// <summary>Checkerboard conic gradient; opaque in TR and BL quadrants.</summary>
    public static GradientImage Checker() => new ConicGradient
    {
        Repeating = true,
        Stops =
        [
            new GradientStop(Color4.White, Length.FromPercent(0f)),
            new GradientStop(Color4.White, Length.FromPercent(25f)),
            new GradientStop(Color4.Transparent, Length.FromPercent(25f)),
            new GradientStop(Color4.Transparent, Length.FromPercent(50f)),
            new GradientStop(Color4.White, Length.FromPercent(50f)),
            new GradientStop(Color4.White, Length.FromPercent(75f)),
            new GradientStop(Color4.Transparent, Length.FromPercent(75f)),
            new GradientStop(Color4.Transparent, Length.FromPercent(100f)),
        ],
    };

    /// <summary>A texture provider backed by baked cache, atlas pages, or a fixed image.</summary>
    internal sealed class TestTextures : IRasterTextures
    {
        private readonly PaintContext _ctx;
        private readonly Func<TextureRef, RasterTexture> _extra;

        /// <summary>Creates a provider over a paint context.</summary>
        public TestTextures(PaintContext ctx, Func<TextureRef, RasterTexture> extra = null)
        {
            _ctx = ctx;
            _extra = extra;
        }

        /// <summary>Resolves baked, glyph and image textures for the rasteriser.</summary>
        public bool TryGet(in TextureRef texture, out RasterTexture result)
        {
            result = default;
            if (_extra is not null)
            {
                result = _extra(texture);
                if (result.IsValid) return true;
            }
            if (texture.Kind == TextureKind.Baked && _ctx.Baked is not null)
            {
                var t = _ctx.Baked.Get(texture.Id);
                if (t is not null)
                {
                    result = RasterTexture.Rgba((byte[])t.Rgba, t.Width, t.Height, t.Repeat, false);
                    return result.IsValid;
                }
                return false;
            }
            if (texture.Kind == TextureKind.GlyphPage && _ctx.Atlas is not null)
            {
                if (texture.Id >= 0 && texture.Id < _ctx.Atlas.Pages.Count)
                {
                    var p = _ctx.Atlas.Pages[texture.Id];
                    result = RasterTexture.Coverage((byte[])p.Pixels, GlyphAtlas.PageSize, GlyphAtlas.PageSize);
                    return result.IsValid;
                }
                return false;
            }
            return false;
        }
    }

    /// <summary>Fixed intrinsic sizes for image metrics.</summary>
    internal sealed class FixedImages : IImageMetrics
    {
        /// <summary>Size table; unknown URLs report false.</summary>
        public readonly Dictionary<string, (float W, float H)> Sizes = new Dictionary<string, (float, float)>();

        /// <summary>Reports the configured size or false.</summary>
        public bool TryGetSize(string url, out float width, out float height)
        {
            if (url is not null && Sizes.TryGetValue(url, out var s))
            {
                width = s.W; height = s.H;
                return true;
            }
            width = 0f; height = 0f;
            return false;
        }
    }

    /// <summary>Loads a test font face from the Fonts~ folder, or null when unavailable.</summary>
    public static FontFace LoadTestFont()
    {
        try
        {
            string path = TestPaths.Font("RobotoCondensed-Regular.ttf");
            if (!System.IO.File.Exists(path)) return null;
            return FontFace.Load(System.IO.File.ReadAllBytes(path), "test");
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or FormatException) { return null; }
    }

    /// <summary>Every visible box once, the one on top first.</summary>
    public static void TopmostFirst(LayoutBox root, List<LayoutBox> output)
    {
        var boxes = new List<(LayoutBox Box, PageRect Bounds)>();
        BoxBounds.Collect(PaintOrder.Of(root), boxes);
        output.Clear();
        for (int i = boxes.Count - 1; i >= 0; i--) output.Add(boxes[i].Box);
    }
}
