// Oil-lamp flame: an additive, softly animated teardrop on a camera-facing quad.
Shader "Salinlahi/Flame"
{
    Properties
    {
        _Core ("Core colour", Color) = (1.0, 0.92, 0.72, 1)
        _Edge ("Edge colour", Color) = (1.0, 0.45, 0.12, 1)
        _Intensity ("Intensity", Float) = 6
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Core; half4 _Edge; half _Intensity;
            CBUFFER_END
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert (A i) { V o; o.pos = TransformObjectToHClip(i.pos.xyz); o.uv = i.uv; return o; }
            half4 frag (V i) : SV_Target
            {
                float2 p = i.uv - float2(0.5, 0.28);
                float t = _Time.y;
                p.x += sin(p.y * 9.0 + t * 7.0) * 0.025 * saturate(p.y * 3.0);
                // teardrop: wide at the base, narrowing upward
                float w = lerp(0.20, 0.02, saturate(p.y / 0.66));
                float d = length(float2(p.x / max(w, 0.02), (p.y < 0 ? p.y * 3.5 : p.y * 0.9)));
                float body = saturate(1.0 - d);
                body = body * body;
                float core = saturate(1.0 - d * 1.8);
                float blue = saturate(1.0 - length(float2(p.x / 0.12, (p.y + 0.06) * 8.0))) * 0.35;
                half3 col = _Edge.rgb * body + _Core.rgb * core * 1.4 + half3(0.15, 0.25, 0.7) * blue;
                col *= _Intensity * (0.92 + 0.08 * sin(t * 13.0));
                return half4(col, 0);
            }
            ENDHLSL
        }
    }
}
