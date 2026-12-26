// Composite pass: draw the finished page texture over the scene. Premultiplied
// blending matches the page shader, so the page keeps its alpha exactly.
Shader "Hidden/HtmlUi/Composite"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #include "HtmlUiColor.hlsl"

            sampler2D _MainTex;

            struct Attributes
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.vertex = UnityObjectToClipPos(i.vertex);
                o.uv = i.uv;
                o.color = i.color;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float4 tex = tex2D(_MainTex, i.uv);
#if !defined(UNITY_COLORSPACE_GAMMA)
                float a = tex.a;
                float3 rgb = a > 1e-6 ? tex.rgb / a : float3(0.0, 0.0, 0.0);
                float4 result = float4(HtmlUiSrgbToLinear(rgb) * a, a);
#else
                float4 result = tex;
#endif
                return float4(result.rgb * i.color.rgb * i.color.a, result.a * i.color.a);
            }
            ENDCG
        }
    }
    FallBack Off
}
