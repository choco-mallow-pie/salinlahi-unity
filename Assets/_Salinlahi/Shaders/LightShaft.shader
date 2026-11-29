// Soft volumetric-looking sun shaft (additive). Applied to a unit cube stretched along the
// light direction. Fades at the cube's ends and sides, toward the camera, and where it meets
// geometry (depth fade), with slow drifting dust density. Strength is set per renderer.
Shader "Salinlahi/LightShaft"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 0.85, 0.62, 1)
        _Intensity ("Intensity", Float) = 0.11
        _Strength ("Strength", Range(0,1)) = 1
        _DepthFade ("Depth fade (m)", Float) = 0.25
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Front
        ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color; half _Intensity; half _Strength; half _DepthFade;
            CBUFFER_END

            struct A { float4 pos : POSITION; };
            struct V { float4 pos : SV_POSITION; float3 os : TEXCOORD0; float3 ws : TEXCOORD1; float4 sp : TEXCOORD2; };

            V vert (A i)
            {
                V o;
                o.os = i.pos.xyz;
                o.ws = TransformObjectToWorld(i.pos.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.sp = ComputeScreenPos(o.pos);
                return o;
            }

            float hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float noise3(float3 x)
            {
                float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(hash(i), hash(i + float3(1,0,0)), f.x), lerp(hash(i + float3(0,1,0)), hash(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(hash(i + float3(0,0,1)), hash(i + float3(1,0,1)), f.x), lerp(hash(i + float3(0,1,1)), hash(i + float3(1,1,1)), f.x), f.y), f.z);
            }

            half4 frag (V i) : SV_Target
            {
                // march a few samples through the box along the view ray
                float3 camOS = TransformWorldToObject(_WorldSpaceCameraPos);
                float3 dir = normalize(i.os - camOS);
                float2 uv = i.sp.xy / i.sp.w;
                float sceneZ = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float acc = 0;
                const int N = 10;
                // ray/box: entry and exit in object space (box is -0.5..0.5)
                float3 inv = 1.0 / (dir + 1e-6);
                float3 t0 = (-0.5 - camOS) * inv, t1 = (0.5 - camOS) * inv;
                float3 tmin = min(t0, t1), tmax = max(t0, t1);
                float tn = max(max(max(tmin.x, tmin.y), tmin.z), 0), tf = min(min(tmax.x, tmax.y), tmax.z);
                float3 wsDir = normalize(TransformObjectToWorldDir(dir));
                float scale = length(TransformObjectToWorldDir(dir));
                for (int k = 0; k < N; k++)
                {
                    float t = lerp(tn, tf, (k + 0.5) / N);
                    float3 p = camOS + dir * t;
                    float dWorld = t * scale;
                    if (dWorld > sceneZ) break;
                    float side = saturate(1 - length(p.xy) * 2.0);
                    side = side * side * (3 - 2 * side);
                    float along = saturate((p.z + 0.5) * 3.0) * saturate((0.5 - p.z) * 2.0);
                    float3 w = TransformObjectToWorld(p);
                    float dust = 0.65 + 0.7 * noise3(w * 3.0 + float3(0, _Time.y * 0.04, _Time.y * 0.02));
                    acc += side * along * dust;
                }
                acc /= N;
                float nearFade = saturate((length(i.ws - _WorldSpaceCameraPos) - 0.15) / 0.6);
                return half4(_Color.rgb * acc * _Intensity * _Strength * nearFade * (tf - tn) * 4.0, 0);
            }
            ENDHLSL
        }
    }
}
