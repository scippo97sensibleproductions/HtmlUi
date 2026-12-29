#nullable enable
using System;
using System.Threading.Tasks;
using HtmlUi.Css;
using HtmlUi.Paint;

namespace HtmlUi.Raster;

/// <summary>Software renderer for display lists; walks batches in order and delegates shading, sampling and blending.</summary>
public sealed class SoftwareRasterizer
{
    /// <summary>The picture is drawn in so many parts; more than processors, because some parts have more to draw.</summary>
    private const int Bands = 16;

    /// <summary>Renders all batches in order over the background colour into the target image.</summary>
    public void Render(DisplayList list, IRasterTextures textures, RasterImage target, Color4 background)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(target);
        // The page is number 0, drawn last; layers start transparent.
        var frames = new FrameBuffer[list.LayerCount + 1];
        for (int i = 0; i < frames.Length; i++) frames[i] = new FrameBuffer(target.Width, target.Height, i == 0 ? background : Color4.Transparent);
        var vertices = list.Vertices;
        var indices = list.Indices;
        int vertexCount = list.VertexCount;

        RasterTexture[] batchTex = new RasterTexture[list.Batches.Count];
        bool[] batchHas = new bool[list.Batches.Count];
        for (int bi = 0; bi < list.Batches.Count; bi++)
        {
            var batchRef = list.Batches[bi].Texture;
            if (batchRef.Kind is not (TextureKind.None or TextureKind.Layer) && textures != null &&
                textures.TryGet(batchRef, out var tex) && tex.IsValid)
            {
                batchTex[bi] = new RasterTexture(tex.Data, tex.Width, tex.Height, tex.Channels,
                    tex.Repeat || batchRef.Repeat, tex.Pixelated || batchRef.Pixelated);
                batchHas[bi] = true;
            }
        }
        RasterTexture noTex = new RasterTexture([], 0, 0, 4, false, false);

        int h = target.Height;
        int bandHeight = Math.Max(1, (h + Bands - 1) / Bands);
        void DrawBand(int band, int layer)
        {
            int y0 = band * bandHeight;
            int y1 = Math.Min(h, y0 + bandHeight);
            if (y0 >= y1) return;
            for (int bi = 0; bi < list.Batches.Count; bi++)
            {
                var batch = list.Batches[bi];
                if (batch.Layer != layer) continue;
                FrameBuffer? shown = batch.Texture.Kind == TextureKind.Layer ? frames[batch.Texture.Id] : null;
                RasterTexture tex = batchHas[bi] ? batchTex[bi] : noTex;
                int start = Math.Max(0, batch.IndexStart);
                int end = Math.Min(Math.Min(batch.IndexStart + batch.IndexCount, list.IndexCount), indices.Length);
                for (int ti = start; ti + 2 < end; ti += 3)
                {
                    int ia = indices[ti], ib = indices[ti + 1], ic = indices[ti + 2];
                    if ((uint)ia >= (uint)vertexCount || (uint)ib >= (uint)vertexCount || (uint)ic >= (uint)vertexCount) continue;
                    TriangleRasterizer.Draw(vertices[ia], vertices[ib], vertices[ic], tex, shown, frames[layer], y0, y1);
                }
            }
        }

        for (int i = 1; i <= frames.Length; i++)
        {
            int layer = i % frames.Length;
            // The web has a single thread, where waiting for others would hang.
            if (Environment.ProcessorCount > 1) Parallel.For(0, Bands, band => DrawBand(band, layer));
            else
                for (int band = 0; band < Bands; band++) DrawBand(band, layer);
        }

        frames[0].ResolveTo(target);
    }
}
