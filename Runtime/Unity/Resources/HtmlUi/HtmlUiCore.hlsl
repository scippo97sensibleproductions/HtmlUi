// Plain HLSL twin of Runtime/Raster/PixelShader.cs: same function names, order and formulas.
// No Unity includes or macros, so dxc can compile this file as-is (Tools~/build/Unity/check-shader.ps1).
// Per-pixel work: rounded-rect SDF, layer modes (solid, texture, glyph coverage,
// shadow, fading layer) and rectangle clip. Vertex data and formulas must stay in sync with
// the C# side; GpuMatchesRasterTests renders the same page both ways.
float HtmlUiQuadrantRadius(float lx, float ly, float rtl, float rtr, float rbr, float rbl)
{
    if (lx < 0.0) return ly < 0.0 ? rtl : rbl;
    return ly < 0.0 ? rtr : rbr;
}

float HtmlUiLimitRadius(float radius, float hx, float hy)
{
    float limit = max(0.0, min(hx, hy));
    return clamp(radius, 0.0, limit);
}

float HtmlUiSdRoundRect(float lx, float ly, float hx, float hy, float radius)
{
    float qx = abs(lx) - (hx - radius);
    float qy = abs(ly) - (hy - radius);
    float ox = max(qx, 0.0);
    float oy = max(qy, 0.0);
    return sqrt(ox * ox + oy * oy) + min(max(qx, qy), 0.0) - radius;
}

float HtmlUiCutRadius(float radius, float spread)
{
    return radius > 0.0 ? max(radius - spread, 0.0) : 0.0;
}

float HtmlUiGrowRadius(float radius, float spread)
{
    return radius > 0.0 ? max(radius + spread, 0.0) : 0.0;
}

float HtmlUiEdge(float l, float h, float a)
{
    return clamp(0.5 + (h - abs(l)) * a, 0.0, 1.0);
}

float HtmlUiBox(float lx, float ly, float hx, float hy, float rtl, float rtr, float rbr, float rbl, float ax, float ay)
{
    float r = HtmlUiLimitRadius(HtmlUiQuadrantRadius(lx, ly, rtl, rtr, rbr, rbl), hx, hy);
    if (r == 0.0) return HtmlUiEdge(lx, hx, ax) * HtmlUiEdge(ly, hy, ay);
    float sd = HtmlUiSdRoundRect(lx, ly, hx, hy, r);
    return clamp(0.5 - sd * min(ax, ay), 0.0, 1.0);
}

float HtmlUiG(float x, float h, float s);
float HtmlUiErf(float x);

float HtmlUiNormalCdf(float x)
{
    return 0.5 * (1.0 + HtmlUiErf(x * 0.70710678));
}

float HtmlUiErf(float x)
{
    float sign = x < 0.0 ? -1.0 : 1.0;
    float ax = abs(x);
    float t = 1.0 / (1.0 + 0.3275911 * ax);
    float y = 1.0 - (((((1.061405429 * t - 1.453152027) * t) + 1.421413741) * t - 0.284496736) * t + 0.254829592) * t * exp(-ax * ax);
    return sign * y;
}

float HtmlUiSoft(float lx, float ly, float hx, float hy, float rtl, float rtr, float rbr, float rbl, float sigma, float ax, float ay)
{
    float r = HtmlUiLimitRadius(HtmlUiQuadrantRadius(lx, ly, rtl, rtr, rbr, rbl), hx, hy);
    if (sigma <= 0.01) return HtmlUiBox(lx, ly, hx, hy, rtl, rtr, rbr, rbl, ax, ay);
    if (r == 0.0) return HtmlUiG(lx, hx, sigma) * HtmlUiG(ly, hy, sigma);
    return 1.0 - HtmlUiNormalCdf(HtmlUiSdRoundRect(lx, ly, hx, hy, r) / sigma);
}

float HtmlUiG(float x, float h, float s)
{
    return HtmlUiNormalCdf((x + h) / s) - HtmlUiNormalCdf((x - h) / s);
}

// Shade mirrors PixelShader.Shade: mode and premultiplication follow the C# switch exactly.
float4 HtmlUiShade(
    float2 L, float2 H,
    float4 radii, float4 borders,
    float2 clipL, float2 clipH, float4 clipRadii, float2 clipA,
    float2 aaA, float2 uv, float mode, float blur,
    float4 color, float4 tex)
{
    float lx = L.x, ly = L.y, hx = H.x, hy = H.y;
    float ax = max(aaA.x, 0.0), ay = max(aaA.y, 0.0);
    float coverage = 0.0;
    float3 srgb = float3(0.0, 0.0, 0.0);

    if (mode >= 0.5 && mode < 1.5)
    {
        float outer = HtmlUiBox(lx, ly, hx, hy, radii.x, radii.y, radii.z, radii.w, ax, ay);
        float bl = borders.w, br = borders.y, bt = borders.x, bb = borders.z;
        float ihx = hx - (bl + br) * 0.5;
        float ihy = hy - (bt + bb) * 0.5;
        float icx = (bl - br) * 0.5;
        float icy = (bt - bb) * 0.5;
        float irtl = max(radii.x - max(bt, bl), 0.0);
        float irtr = max(radii.y - max(bt, br), 0.0);
        float irbr = max(radii.z - max(bb, br), 0.0);
        float irbl = max(radii.w - max(bb, bl), 0.0);
        float inner = HtmlUiBox(lx - icx, ly - icy, ihx, ihy, irtl, irtr, irbr, irbl, ax, ay);
        coverage = clamp(outer - inner, 0.0, 1.0);
        srgb = color.rgb;
    }
    else if (mode >= 1.5 && mode < 2.5)
    {
        coverage = HtmlUiBox(lx, ly, hx, hy, radii.x, radii.y, radii.z, radii.w, ax, ay) * tex.a;
        srgb = tex.rgb * color.rgb;
    }
    else if (mode >= 2.5 && mode < 3.5)
    {
        coverage = tex.r;
        srgb = color.rgb;
    }
    else if (mode >= 3.5 && mode < 4.5)
    {
        // Radii carry the hole radii; spread grows them to the outer radii.
        float ox = borders.x, oy = borders.y;
        float sx = borders.z, sy = borders.w;
        float spread = hx - sx;
        float softOuter = HtmlUiSoft(lx, ly, hx, hy, HtmlUiGrowRadius(radii.x, spread), HtmlUiGrowRadius(radii.y, spread), HtmlUiGrowRadius(radii.z, spread), HtmlUiGrowRadius(radii.w, spread), blur, ax, ay);
        float cut = HtmlUiBox(lx - ox, ly - oy, sx, sy, radii.x, radii.y, radii.z, radii.w, ax, ay);
        coverage = softOuter * (1.0 - cut);
        srgb = color.rgb;
    }
    else if (mode >= 4.5 && mode < 5.5)
    {
        float outer = HtmlUiBox(lx, ly, hx, hy, radii.x, radii.y, radii.z, radii.w, ax, ay);
        float ox = borders.x, oy = borders.y;
        float sx = borders.z, sy = borders.w;
        float spread = hx - sx;
        float inner = HtmlUiSoft(lx - ox, ly - oy, sx, sy, HtmlUiCutRadius(radii.x, spread), HtmlUiCutRadius(radii.y, spread), HtmlUiCutRadius(radii.z, spread), HtmlUiCutRadius(radii.w, spread), blur, ax, ay);
        coverage = outer * (1.0 - inner);
        srgb = color.rgb;
    }
    else if (mode >= 5.5 && mode < 6.5)
    {
        // A layer is premultiplied already, so its colours are not multiplied by its alpha again.
        float4 outTex = tex * (color.a * HtmlUiBox(clipL.x, clipL.y, clipH.x, clipH.y, clipRadii.x, clipRadii.y, clipRadii.z, clipRadii.w, clipA.x, clipA.y));
        if (clipH.x == 1.0)
        {
            // A filter rides on this quad (see PixelShader.cs): the composed 4x3 matrix is in
            // L, radii, borders, clipRadii and aaA. The texel is already premultiplied and the
            // matrix acts on it; opacity multiplies once. Blur is a CPU sampling concern.
            float4 src = outTex;
            float4 dst;
            dst.r = clamp(L.x * src.r + L.y * src.g + radii.x * src.b + radii.y * src.a, 0.0, 1.0);
            dst.g = clamp(radii.z * src.r + radii.w * src.g + borders.x * src.b + borders.y * src.a, 0.0, 1.0);
            dst.b = clamp(borders.z * src.r + borders.w * src.g + clipRadii.x * src.b + clipRadii.y * src.a, 0.0, 1.0);
            dst.a = clamp(clipRadii.z * src.r + clipRadii.w * src.g + aaA.x * src.b + aaA.y * src.a, 0.0, 1.0);
            return dst;
        }
        return outTex;
    }
    else
    {
        coverage = HtmlUiBox(lx, ly, hx, hy, radii.x, radii.y, radii.z, radii.w, ax, ay);
        srgb = color.rgb;
    }

    float clip = HtmlUiBox(clipL.x, clipL.y, clipH.x, clipH.y, clipRadii.x, clipRadii.y, clipRadii.z, clipRadii.w, clipA.x, clipA.y);
    float a = coverage * color.a * clip;
    if (a <= 0.0) return float4(0.0, 0.0, 0.0, 0.0);
    return float4(srgb * a, a);
}
