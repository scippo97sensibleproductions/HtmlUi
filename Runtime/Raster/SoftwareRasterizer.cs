#nullable enable
using System;
using System.Collections.Generic;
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
    public static void Render(DisplayList list, IRasterTextures textures, RasterImage target, Color4 background)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(target);
        // The page is number 0, drawn last; layers start transparent.
        var frames = new FrameBuffer[list.LayerCount + 1];
        for (int i = 0; i < frames.Length; i++) frames[i] = new FrameBuffer(target.Width, target.Height, i == 0 ? background : Color4.Transparent);
        // Spans cannot be captured by the parallel band lambda below; the lists are read through
        // the index accessors instead, which are equally allocation-free.
        int vertexCountForBand = list.VertexCount;

        RasterTexture[] batchTex = new RasterTexture[list.Batches.Count];
        bool[] batchHas = new bool[list.Batches.Count];
        for (int bi = 0; bi < list.Batches.Count; bi++)
        {
            var batchRef = list.Batches[bi].Texture;
            if (batchRef.Kind is not (TextureKind.None or TextureKind.Layer) && textures != null &&
                textures.TryGet(batchRef, out var tex) && tex.IsValid)
            {
                batchTex[bi] = new RasterTexture((byte[])tex.Data, tex.Width, tex.Height, tex.Channels,
                    tex.Repeat || batchRef.Repeat, tex.Pixelated || batchRef.Pixelated);
                batchHas[bi] = true;
            }
        }
        RasterTexture noTex = new RasterTexture([], 0, 0, 4, false, false);

        int h = target.Height;
        int bandHeight = Math.Max(1, (h + Bands - 1) / Bands);

        // Bin triangles into the bands their height touches, in batch order, so a band visits only its own triangles
        // instead of every triangle on the page. Per-band order is unchanged, so blending is unchanged.
        var bins = new List<(int Batch, int Ti)>[frames.Length][];
        for (int layer = 0; layer < bins.Length; layer++)
        {
            bins[layer] = new List<(int, int)>[Bands];
            for (int band = 0; band < Bands; band++) bins[layer][band] = [];
        }
        for (int bi = 0; bi < list.Batches.Count; bi++)
        {
            var batch = list.Batches[bi];
            if ((uint)batch.Layer >= (uint)bins.Length) continue;
            int start = Math.Max(0, batch.IndexStart);
            int end = Math.Min(batch.IndexStart + batch.IndexCount, list.IndexCount);
            for (int ti = start; ti + 2 < end; ti += 3)
            {
                int ia = list.IndexAt(ti), ib = list.IndexAt(ti + 1), ic = list.IndexAt(ti + 2);
                if ((uint)ia >= (uint)vertexCountForBand || (uint)ib >= (uint)vertexCountForBand || (uint)ic >= (uint)vertexCountForBand) continue;
                double minY = Math.Min(list.VertexAt(ia).Y, Math.Min(list.VertexAt(ib).Y, list.VertexAt(ic).Y));
                double maxY = Math.Max(list.VertexAt(ia).Y, Math.Max(list.VertexAt(ib).Y, list.VertexAt(ic).Y));
                if (!double.IsFinite(minY) || !double.IsFinite(maxY)) continue;
                int lo = Math.Clamp((int)Math.Floor(minY) / bandHeight, 0, Bands - 1);
                int hi = Math.Clamp(((int)Math.Ceiling(maxY) - 1) / bandHeight, 0, Bands - 1);
                for (int band = lo; band <= hi; band++) bins[batch.Layer][band].Add((bi, ti));
            }
        }

        void DrawBand(int band, int layer)
        {
            if ((uint)band >= (uint)Bands || (uint)layer >= (uint)bins.Length) return;
            int y0 = band * bandHeight;
            int y1 = Math.Min(h, y0 + bandHeight);
            if (y0 >= y1) return;
            foreach (var (bi, ti) in bins[layer][band])
            {
                var batch = list.Batches[bi];
                FrameBuffer? shown = batch.Texture.Kind == TextureKind.Layer ? frames[batch.Texture.Id] : null;
                RasterTexture tex = batchHas[bi] ? batchTex[bi] : noTex;
                int ia = list.IndexAt(ti), ib = list.IndexAt(ti + 1), ic = list.IndexAt(ti + 2);
                TriangleRasterizer.Draw(list.VertexAt(ia), list.VertexAt(ib), list.VertexAt(ic), tex, shown, frames[layer], y0, y1);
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
