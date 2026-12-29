// Page shader: one textured rounded quad per paint vertex, premultiplied
// blending (One, OneMinusSrcAlpha) to match the C# software rasterizer
// (Runtime/Raster). Includes HtmlUiCore.hlsl for the per-pixel maths and
// HtmlUiColor.hlsl for sRGB conversion. The comparison test
// GpuMatchesRasterTests keeps the two implementations from drifting.
Shader "Hidden/HtmlUi/Page"
{
    Properties
    {
        _HtmlUiViewport ("Viewport", Vector) = (1, 1, 1, 0)
        _HtmlUiTexture ("Texture", 2D) = "white" {}
        _HtmlUiFlipV ("FlipV", Float) = 0
        _HtmlUiRepeat ("Repeat", Float) = 0
        _HtmlUiPixelated ("Pixelated", Float) = 0
        _HtmlUiTextureIsSrgb ("IsSrgb", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #include "HtmlUiColor.hlsl"
            #include "HtmlUiCore.hlsl"

            float4 _HtmlUiViewport;
            float _HtmlUiFlipV;
            float _HtmlUiRepeat;
            float _HtmlUiPixelated;
            float _HtmlUiTextureIsSrgb;
            Texture2D<float4> _HtmlUiTexture;

            struct Attributes
            {
                float3 position : POSITION;
                float4 color : COLOR;
                float4 tc0 : TEXCOORD0;
                float4 tc1 : TEXCOORD1;
                float4 tc2 : TEXCOORD2;
                float4 tc3 : TEXCOORD3;
                float4 tc4 : TEXCOORD4;
                float4 tc5 : TEXCOORD5;
                float4 tc6 : TEXCOORD6;
            };

            struct Varyings
            {
                float4 pos : SV_POSITION;
                nointerpolation float4 color : COLOR0;
                float2 L : TEXCOORD0;
                nointerpolation float2 H : TEXCOORD1;
                nointerpolation float4 radii : TEXCOORD2;
                nointerpolation float4 borders : TEXCOORD3;
                float2 clipL : TEXCOORD4;
                nointerpolation float2 clipH : TEXCOORD5;
                nointerpolation float4 clipRadii : TEXCOORD6;
                nointerpolation float2 clipA : TEXCOORD7;
                nointerpolation float2 aaA : TEXCOORD8;
                float2 uv : TEXCOORD9;
                nointerpolation float mode : TEXCOORD10;
                nointerpolation float blur : TEXCOORD11;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float2 ndc = i.position.xy / _HtmlUiViewport.xy * 2.0 - 1.0;
                ndc.y *= _HtmlUiViewport.z;
                o.pos = float4(ndc, 0.0, 1.0);
                o.color = i.color;
                o.L = i.tc0.xy;
                o.H = i.tc0.zw;
                o.radii = i.tc2;
                o.borders = i.tc3;
                o.clipL = i.tc4.xy;
                o.clipH = i.tc4.zw;
                o.clipRadii = i.tc6;
                o.clipA = i.tc5.zw;
                o.aaA = i.tc5.xy;
                o.uv = i.tc1.xy;
                o.mode = i.tc1.z;
                o.blur = i.tc1.w;
                return o;
            }

            int HtmlUiWrapIndex(int index, int size)
            {
                if (size <= 0) return 0;
                if (_HtmlUiRepeat > 0.5)
                {
                    int m = index % size;
                    return m < 0 ? m + size : m;
                }
                return clamp(index, 0, size - 1);
            }

            float4 HtmlUiLoadTexel(int2 p, int2 texelSize)
            {
                int2 q = int2(HtmlUiWrapIndex(p.x, texelSize.x), HtmlUiWrapIndex(p.y, texelSize.y));
                float4 texel = _HtmlUiTexture.Load(int3(q, 0));
                // Loading an sRGB texture already yields linear; the page blends in sRGB.
                if (_HtmlUiTextureIsSrgb > 0.5) texel.rgb = HtmlUiLinearToSrgb(texel.rgb);
                return texel;
            }

            float4 HtmlUiFetchRgba(float2 uv, int2 texelSize)
            {
                if (_HtmlUiPixelated > 0.5)
                {
                    int2 p = int2(floor(uv * texelSize));
                    float4 t = HtmlUiLoadTexel(p, texelSize);
                    return float4(t.rgb * t.a, t.a);
                }
                float2 g = uv * texelSize - 0.5;
                int2 corner = int2(floor(g));
                float2 f = g - corner;
                float4 c00 = HtmlUiLoadTexel(corner + int2(0, 0), texelSize);
                float4 c10 = HtmlUiLoadTexel(corner + int2(1, 0), texelSize);
                float4 c01 = HtmlUiLoadTexel(corner + int2(0, 1), texelSize);
                float4 c11 = HtmlUiLoadTexel(corner + int2(1, 1), texelSize);
                float a = lerp(lerp(c00.a, c10.a, f.x), lerp(c01.a, c11.a, f.x), f.y);
                float3 rgb = lerp(lerp(c00.rgb * c00.a, c10.rgb * c10.a, f.x),
                                  lerp(c01.rgb * c01.a, c11.rgb * c11.a, f.x), f.y);
                return float4(rgb, a);
            }

            float4 HtmlUiFetchSingle(float2 uv, int2 texelSize)
            {
                float2 g = uv * texelSize - 0.5;
                int2 corner = int2(floor(g));
                float2 f = g - corner;
                float c00 = HtmlUiLoadTexel(corner + int2(0, 0), texelSize).r;
                float c10 = HtmlUiLoadTexel(corner + int2(1, 0), texelSize).r;
                float c01 = HtmlUiLoadTexel(corner + int2(0, 1), texelSize).r;
                float c11 = HtmlUiLoadTexel(corner + int2(1, 1), texelSize).r;
                float c = lerp(lerp(c00, c10, f.x), lerp(c01, c11, f.x), f.y);
                return float4(c, c, c, 1.0);
            }

            float4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                if (_HtmlUiFlipV > 0.5) uv.y = 1.0 - uv.y;
                float4 tex = float4(0.0, 0.0, 0.0, 0.0);
                bool textured = i.mode >= 1.5 && i.mode < 3.5;
                float4 prem = float4(0.0, 0.0, 0.0, 0.0);
                // A layer has the size of the target, so it is read pixel by pixel. uv says how far right and down the
                // group was moved in it; the rows of a render texture start at the bottom (see vert).
                if (i.mode >= 5.5) tex = _HtmlUiTexture.Load(int3(int2(i.pos.xy) + int2(round(uv.x), -round(uv.y)), 0));
                if (textured)
                {
                    uint2 dim;
                    _HtmlUiTexture.GetDimensions(dim.x, dim.y);
                    int2 texelSize = int2(dim.x, dim.y);
                    prem = i.mode < 2.5 ? HtmlUiFetchRgba(uv, texelSize) : HtmlUiFetchSingle(uv, texelSize);
                    float a = prem.a;
                    float3 rgb = a > 1e-6 ? prem.rgb / a : float3(0.0, 0.0, 0.0);
                    tex = float4(rgb, a);
                }
                return HtmlUiShade(i.L, i.H, i.radii, i.borders, i.clipL, i.clipH, i.clipRadii, i.clipA, i.aaA, uv, i.mode, i.blur, i.color, tex);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
