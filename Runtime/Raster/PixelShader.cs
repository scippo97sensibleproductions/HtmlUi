#nullable enable
using System;
using HtmlUi.Css;
using HtmlUi.Paint;

namespace HtmlUi.Raster;

/// <summary>
/// Mirror of Runtime/Unity/Resources/HtmlUi/HtmlUiCore.hlsl. Change both or neither.
/// Evaluates section 5.5 of the architecture contract for one interpolated vertex.
/// </summary>
public static class PixelShader
{
    /// <summary>Shades one interpolated vertex with a sampled texel into premultiplied output.</summary>
    public static void Shade(in PaintVertex interpolated, Color4 texel, out float r, out float g, out float b, out float a)
    {
        PaintVertex v = interpolated;
        float lx = v.LX, ly = v.LY, hx = v.HX, hy = v.HY;
        float ax = Math.Max(v.AX, 0f), ay = Math.Max(v.AY, 0f);
        float coverage;
        float sr, sg, sb;

        switch ((PaintMode)(int)v.Mode)
        {
            case PaintMode.Border:
            {
                float outer = Box(lx, ly, hx, hy, v.RTL, v.RTR, v.RBR, v.RBL, ax, ay);
                float bl = v.BL, br = v.BR, bt = v.BT, bb = v.BB;
                float ihx = hx - (bl + br) * 0.5f;
                float ihy = hy - (bt + bb) * 0.5f;
                float icx = (bl - br) * 0.5f;
                float icy = (bt - bb) * 0.5f;
                float irtl = Math.Max(v.RTL - Math.Max(bt, bl), 0f);
                float irtr = Math.Max(v.RTR - Math.Max(bt, br), 0f);
                float irbr = Math.Max(v.RBR - Math.Max(bb, br), 0f);
                float irbl = Math.Max(v.RBL - Math.Max(bb, bl), 0f);
                float inner = Box(lx - icx, ly - icy, ihx, ihy, irtl, irtr, irbr, irbl, ax, ay);
                coverage = Math.Clamp(outer - inner, 0f, 1f);
                sr = v.R; sg = v.G; sb = v.B;
                break;
            }
            case PaintMode.Texture:
            {
                coverage = Box(lx, ly, hx, hy, v.RTL, v.RTR, v.RBR, v.RBL, ax, ay) * texel.A;
                sr = texel.R * v.R; sg = texel.G * v.G; sb = texel.B * v.B;
                break;
            }
            case PaintMode.Glyph:
            {
                coverage = texel.R;
                sr = v.R; sg = v.G; sb = v.B;
                break;
            }
            case PaintMode.OuterShadow:
            {
                // Radii fields carry the hole radii; spread (derived from the box sizes) grows
                // them to the outer radii. Negative spread shrinks, never below zero.
                float ox = v.BT, oy = v.BR;
                float sx = v.BB, sy = v.BL;
                float spread = hx - sx;
                float softOuter = Soft(lx, ly, hx, hy, GrowRadius(v.RTL, spread), GrowRadius(v.RTR, spread), GrowRadius(v.RBR, spread), GrowRadius(v.RBL, spread), v.Blur, ax, ay);
                float cut = Box(lx - ox, ly - oy, sx, sy, v.RTL, v.RTR, v.RBR, v.RBL, ax, ay);
                coverage = softOuter * (1f - cut);
                sr = v.R; sg = v.G; sb = v.B;
                break;
            }
            case PaintMode.InsetShadow:
            {
                float outer = Box(lx, ly, hx, hy, v.RTL, v.RTR, v.RBR, v.RBL, ax, ay);
                float ox = v.BT, oy = v.BR;
                float sx = v.BB, sy = v.BL;
                float spread = hx - sx;
                float inner = Soft(lx - ox, ly - oy, sx, sy, CutRadius(v.RTL, spread), CutRadius(v.RTR, spread), CutRadius(v.RBR, spread), CutRadius(v.RBL, spread), v.Blur, ax, ay);
                coverage = outer * (1f - inner);
                sr = v.R; sg = v.G; sb = v.B;
                break;
            }
            case PaintMode.Layer:
            {
                // A layer is premultiplied already, so its colours are not multiplied by its alpha again.
                float opacity = v.A * Box(v.CX, v.CY, v.CHX, v.CHY, v.CRTL, v.CRTR, v.CRBR, v.CRBL, v.CAX, v.CAY);
                r = texel.R * opacity; g = texel.G * opacity; b = texel.B * opacity; a = texel.A * opacity;
                if (v.CHX == 1f)
                {
                    // A filter rides on this quad: the composed matrix is in LX/LY, RTL..RBL, BT..BL, CRTL..CRBL, AX/AY (see GroupOpacity).
                    // r/g/b/a here are already premultiplied by the layer opacity above, matching the HLSL twin.
                    float fr = v.LX * r + v.LY * g + v.RTL * b + v.RTR * a;
                    float fg = v.RBR * r + v.RBL * g + v.BT * b + v.BR * a;
                    float fb = v.BB * r + v.BL * g + v.CRTL * b + v.CRTR * a;
                    float fa = v.CRBR * r + v.CRBL * g + v.AX * b + v.AY * a;
                    r = Math.Clamp(fr, 0f, 1f); g = Math.Clamp(fg, 0f, 1f); b = Math.Clamp(fb, 0f, 1f); a = Math.Clamp(fa, 0f, 1f);
                }
                return;
            }
            default: // Solid = 0
            {
                coverage = Box(lx, ly, hx, hy, v.RTL, v.RTR, v.RBR, v.RBL, ax, ay);
                sr = v.R; sg = v.G; sb = v.B;
                break;
            }
        }

        float clip = Box(v.CX, v.CY, v.CHX, v.CHY, v.CRTL, v.CRTR, v.CRBR, v.CRBL, v.CAX, v.CAY);
        a = coverage * v.A * clip;
        if (a <= 0f) { r = 0f; g = 0f; b = 0f; a = 0f; return; }
        r = sr * a; g = sg * a; b = sb * a;
    }

    /// <summary>Radius of the corner in l's quadrant: TL for l.x&lt;0,l.y&lt;0, TR for l.x&gt;=0,l.y&lt;0, BR for l.x&gt;=0,l.y&gt;=0, else BL.</summary>
    internal static float QuadrantRadius(float lx, float ly, float rtl, float rtr, float rbr, float rbl)
    {
        if (lx < 0f) return ly < 0f ? rtl : rbl;
        return ly < 0f ? rtr : rbr;
    }

    /// <summary>Limits a corner radius to max(0, min(h.x, h.y)) so degenerate boxes never make a clamp bound negative.</summary>
    internal static float LimitRadius(float radius, float hx, float hy)
    {
        float limit = Math.Max(0f, Math.Min(hx, hy));
        return Math.Clamp(radius, 0f, limit);
    }

    /// <summary>Signed distance helper mirroring the shader: sdRoundRect(l, h, r).</summary>
    internal static float SdRoundRect(float lx, float ly, float hx, float hy, float radius)
    {
        float qx = Math.Abs(lx) - (hx - radius);
        float qy = Math.Abs(ly) - (hy - radius);
        float ox = Math.Max(qx, 0f), oy = Math.Max(qy, 0f);
        return MathF.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0f) - radius;
    }

    /// <summary>The corner radius of a box that is smaller by the spread on every side. Sharp corners stay sharp.</summary>
    internal static float CutRadius(float radius, float spread) => radius > 0f ? Math.Max(radius - spread, 0f) : 0f;

    /// <summary>The corner radius of a box that is larger by the spread on every side. Sharp corners stay sharp.</summary>
    internal static float GrowRadius(float radius, float spread) => radius > 0f ? Math.Max(radius + spread, 0f) : 0f;

    /// <summary>One-axis coverage ramp across an edge: saturate(0.5 + (h − |l|)·a).</summary>
    internal static float Edge(float l, float h, float a)
    {
        float t = 0.5f + (h - Math.Abs(l)) * a;
        return Math.Clamp(t, 0f, 1f);
    }

    /// <summary>Rounded-rect coverage (see architecture §5.5); mirrors HtmlUiCore.hlsl exactly.</summary>
    internal static float Box(float lx, float ly, float hx, float hy, float rtl, float rtr, float rbr, float rbl, float ax, float ay)
    {
        float r = LimitRadius(QuadrantRadius(lx, ly, rtl, rtr, rbr, rbl), hx, hy);
        if (r == 0f)
            return Edge(lx, hx, ax) * Edge(ly, hy, ay);
        float sd = SdRoundRect(lx, ly, hx, hy, r);
        return Math.Clamp(0.5f - sd * Math.Min(ax, ay), 0f, 1f);
    }

    /// <summary>Gaussian-softened rounded-rect coverage for shadows.</summary>
    internal static float Soft(float lx, float ly, float hx, float hy, float rtl, float rtr, float rbr, float rbl, float sigma, float ax, float ay)
    {
        float r = LimitRadius(QuadrantRadius(lx, ly, rtl, rtr, rbr, rbl), hx, hy);
        if (sigma <= 0.01f)
            return Box(lx, ly, hx, hy, rtl, rtr, rbr, rbl, ax, ay);
        if (r == 0f)
            return G(lx, hx, sigma) * G(ly, hy, sigma);
        return 1f - NormalCdf(SdRoundRect(lx, ly, hx, hy, r) / sigma);
    }

    /// <summary>Gaussian coverage of one axis interval.</summary>
    private static float G(float x, float h, float s)
    {
        return NormalCdf((x + h) / s) - NormalCdf((x - h) / s);
    }

    /// <summary>Normal CDF via the error function.</summary>
    internal static float NormalCdf(float x)
    {
        return 0.5f * (1f + Erf(x * 0.70710678f));
    }

    /// <summary>Abramowitz–Stegun approximation of erf.</summary>
    private static float Erf(float x)
    {
        float sign = x < 0f ? -1f : 1f;
        float ax = Math.Abs(x);
        float t = 1f / (1f + 0.3275911f * ax);
        float y = 1f - (((((1.061405429f * t - 1.453152027f) * t) + 1.421413741f) * t - 0.284496736f) * t + 0.254829592f) * t * MathF.Exp(-ax * ax);
        return sign * y;
    }
}
