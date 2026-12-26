// sRGB piecewise conversions shared by the page and composite shaders. Plain HLSL, no Unity macros.
// HtmlUiSrgbToLinear / HtmlUiLinearToSrgb are exact inverses (a round trip is
// checked in check-shader.ps1), so a page drawn through both stays unchanged.

float3 HtmlUiSrgbToLinear(float3 c)
{
    float3 lo = c / 12.92;
    float3 hi = pow(max((c + 0.055) / 1.055, 0.0), 2.4);
    return lerp(lo, hi, step(0.04045, c));
}

float3 HtmlUiLinearToSrgb(float3 c)
{
    float3 lo = c * 12.92;
    float3 hi = 1.055 * pow(max(c, 0.0), 1.0 / 2.4) - 0.055;
    return lerp(lo, hi, step(0.0031308, c));
}
