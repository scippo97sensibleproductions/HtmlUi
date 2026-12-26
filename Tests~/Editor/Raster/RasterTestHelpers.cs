using System;
using HtmlUi.Css;
using HtmlUi.Paint;
using HtmlUi.Raster;

namespace HtmlUi.Tests.Raster;

/// <summary>Builds display lists and vertices for raster tests so each test states only its geometry.</summary>
internal static class RasterTestHelpers
{
    /// <summary>Solid vertex.</summary>
    public static PaintVertex SolidVertex(float x, float y, float lx, float ly, float hx, float hy, Color4 color)
    {
        return new PaintVertex
        {
            X = x, Y = y,
            R = color.R, G = color.G, B = color.B, A = color.A,
            LX = lx, LY = ly, HX = hx, HY = hy,
            U = 0f, V = 0f, Mode = (float)PaintMode.Solid, Blur = 0f,
            RTL = 0f, RTR = 0f, RBR = 0f, RBL = 0f,
            BT = 0f, BR = 0f, BB = 0f, BL = 0f,
            CX = 0f, CY = 0f, CHX = 1e6f, CHY = 1e6f,
            AX = 1f, AY = 1f, CAX = 1f, CAY = 1f,
        };
    }

    /// <summary>Adds an axis-aligned quad spanning the given device rectangle as two triangles.</summary>
    public static void AddQuad(DisplayList list, float x0, float y0, float x1, float y1,
        float cx, float cy, float hx, float hy, Color4 color, PaintMode mode = PaintMode.Solid,
        TextureRef texture = default, float blur = 0f, float radius = 0f,
        float u0 = 0f, float v0 = 0f, float u1 = 1f, float v1 = 1f)
    {
        var tl = SolidVertex(x0, y0, -hx, -hy, hx, hy, color);
        var tr = SolidVertex(x1, y0, hx, -hy, hx, hy, color);
        var br = SolidVertex(x1, y1, hx, hy, hx, hy, color);
        var bl = SolidVertex(x0, y1, -hx, hy, hx, hy, color);
        SetMode(ref tl, mode, blur, radius, u0, v0);
        SetMode(ref tr, mode, blur, radius, u1, v0);
        SetMode(ref br, mode, blur, radius, u1, v1);
        SetMode(ref bl, mode, blur, radius, u0, v1);
        _ = cx; _ = cy;
        int a = list.AddVertex(tl);
        int b = list.AddVertex(tr);
        int c = list.AddVertex(br);
        int d = list.AddVertex(bl);
        if (texture.Kind != TextureKind.None) list.UseTexture(texture);
        list.AddTriangle(a, b, c);
        list.AddTriangle(a, c, d);
    }

    static void SetMode(ref PaintVertex v, PaintMode mode, float blur, float radius, float u, float vv)
    {
        v.Mode = (float)mode;
        v.Blur = blur;
        v.RTL = radius; v.RTR = radius; v.RBR = radius; v.RBL = radius;
        v.U = u; v.V = vv;
    }

    /// <summary>Sets the same value on every vertex added so far that lacks it (border/shadow/clip tests).</summary>
    public static void SetAllVertices(DisplayList list, Action<PaintVertex> mutate)
    {
        for (int i = 0; i < list.VertexCount; i++)
        {
            var v = list.Vertices[i];
            mutate(v);
            list.Vertices[i] = v;
        }
    }

    /// <summary>A texture provider backed by a fixed table, for deterministic sampling tests.</summary>
    public sealed class FixedTextures : IRasterTextures
    {
        private readonly Func<TextureRef, RasterTexture> getter;
        public FixedTextures(Func<TextureRef, RasterTexture> getter) { this.getter = getter; }
        /// <summary>Try get.</summary>
        public bool TryGet(in TextureRef texture, out RasterTexture result)
        {
            result = getter(texture);
            return result.IsValid;
        }
    }

    /// <summary>Renders a single quad list onto a fresh image.</summary>
    public static RasterImage RenderSingle(int w, int h, Action<DisplayList> build,
        IRasterTextures textures, Color4 background)
    {
        var list = new DisplayList();
        build(list);
        var img = new RasterImage(w, h);
        new SoftwareRasterizer().Render(list, textures, img, background);
        return img;
    }
}
