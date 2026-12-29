#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using HtmlUi.Text;

namespace HtmlUi.Paint;

/// <summary>
/// Draws the glyphs of a text shadow into one mask and blurs it. The whole text is blurred at once, as in a browser:
/// letters blurred one by one would be too faint where their glow overlaps.
/// </summary>
internal sealed class TextShadowBaker
{
    /// <summary>Longest side of a mask in texels. Only outlines far outside their em box can reach it.</summary>
    public const int MaxSide = 4096;

    /// <summary>The blur is cut off after so many sigmas.</summary>
    private const float Reach = 3f;

    private readonly GlyphRasterizer rasterizer = new();

    /// <summary>Scratch glyphs with their places relative to the start of the text.</summary>
    private readonly List<(GlyphBitmap Bitmap, int X, int Y)> glyphs = [];

    /// <summary>Scratch masks: before and after the horizontal pass.</summary>
    private float[] mask = [];
    private float[] blurred = [];

    /// <summary>Bakes a white texture whose alpha is the blurred text; it has no size when the glyphs draw nothing.</summary>
    public BakedTexture Bake(int id, in TextShadowRequest request)
    {
        int left = int.MaxValue, top = int.MaxValue, right = int.MinValue, bottom = int.MinValue;
        glyphs.Clear();
        foreach (var glyph in request.Glyphs)
        {
            if (glyph.Face is null || !float.IsFinite(glyph.X)) continue;
            float pen = glyph.X * request.Density + request.Phase;
            float whole = MathF.Floor(pen);
            var bitmap = rasterizer.Rasterize(glyph.Face.Outline(glyph.Glyph), request.FontSize * request.Density, pen - whole);
            if (bitmap.Width <= 0 || bitmap.Height <= 0) continue;
            int x = (int)whole + bitmap.Left;
            glyphs.Add((bitmap, x, bitmap.Top));
            left = Math.Min(left, x);
            top = Math.Min(top, bitmap.Top);
            right = Math.Max(right, x + bitmap.Width);
            bottom = Math.Max(bottom, bitmap.Top + bitmap.Height);
        }
        if (glyphs.Count == 0) return new BakedTexture { Id = id };

        int radius = Math.Max((int)MathF.Ceiling(request.Sigma * Reach), 1);
        left -= radius;
        top -= radius;
        int width = Math.Min(right + radius - left, MaxSide);
        int height = Math.Min(bottom + radius - top, MaxSide);
        Clear(ref mask, width * height);
        Clear(ref blurred, width * height);
        foreach (var (bitmap, x, y) in glyphs) Add(bitmap, x - left, y - top, width, height);
        glyphs.Clear();
        Blur(width, height, Kernel(request.Sigma, radius));
        return new BakedTexture { Id = id, Width = width, Height = height, Left = left, Top = top, Rgba = ToRgba(width * height) };
    }

    /// <summary>Lays one glyph over the mask, so that letters which touch do not count twice.</summary>
    private void Add(GlyphBitmap bitmap, int left, int top, int width, int height)
    {
        int columns = Math.Min(bitmap.Width, width - left), rows = Math.Min(bitmap.Height, height - top);
        for (int y = 0; y < rows; y++)
        {
            int from = y * bitmap.Width, to = (top + y) * width + left;
            for (int x = 0; x < columns; x++)
                mask[to + x] += (1f - mask[to + x]) * (bitmap.Coverage[from + x] / 255f);
        }
    }

    /// <summary>Half of a normalised gaussian: the weight of the centre first.</summary>
    private static float[] Kernel(float sigma, int radius)
    {
        var weights = new float[radius + 1];
        float sum = 0f;
        for (int i = 0; i <= radius; i++)
        {
            weights[i] = MathF.Exp(-0.5f * i * i / (sigma * sigma));
            sum += i == 0 ? weights[i] : 2f * weights[i];
        }
        for (int i = 0; i <= radius; i++) weights[i] /= sum;
        return weights;
    }

    /// <summary>Horizontal pass into the second buffer, vertical pass back. Both add whole weighted rows, which the processor does several texels at a time.</summary>
    private void Blur(int width, int height, float[] weights)
    {
        for (int y = 0; y < height; y++)
        {
            var from = mask.AsSpan(y * width, width);
            var to = blurred.AsSpan(y * width, width);
            AddScaled(to, from, weights[0]);
            for (int i = 1; i < weights.Length && i < width; i++)
            {
                AddScaled(to[i..], from[..^i], weights[i]);
                AddScaled(to[..^i], from[i..], weights[i]);
            }
        }
        mask.AsSpan(0, width * height).Clear();
        for (int y = 0; y < height; y++)
        {
            var to = mask.AsSpan(y * width, width);
            for (int i = 1 - weights.Length; i < weights.Length; i++)
                if (y + i >= 0 && y + i < height) AddScaled(to, blurred.AsSpan((y + i) * width, width), weights[Math.Abs(i)]);
        }
    }

    /// <summary>to += from * weight, for spans of one length.</summary>
    private static void AddScaled(Span<float> to, ReadOnlySpan<float> from, float weight)
    {
        var wideTo = MemoryMarshal.Cast<float, Vector<float>>(to);
        var wideFrom = MemoryMarshal.Cast<float, Vector<float>>(from);
        for (int i = 0; i < wideTo.Length; i++) wideTo[i] += wideFrom[i] * weight;
        for (int i = wideTo.Length * Vector<float>.Count; i < to.Length; i++) to[i] += from[i] * weight;
    }

    private byte[] ToRgba(int count)
    {
        var rgba = new byte[count * 4];
        Array.Fill(rgba, (byte)255);
        for (int i = 0; i < count; i++) rgba[i * 4 + 3] = (byte)(Math.Min(mask[i], 1f) * 255f + 0.5f);
        return rgba;
    }

    /// <summary>Makes room for a mask and empties that part.</summary>
    private static void Clear(ref float[] buffer, int count)
    {
        if (buffer.Length < count) buffer = new float[count];
        else buffer.AsSpan(0, count).Clear();
    }
}
