// Composites the incoming room (render texture) over the outgoing room on screen.
// Outside the matched prop's silhouette, an organic noise front grows outward from the prop's
// contact point. Inside the silhouette (a projected quad) the blend is by time only, so the
// prop's edge never shifts. Used by a full-screen uGUI RawImage (Screen Space Overlay).
Shader "Salinlahi/MatchComposite"
{
    Properties
    {
        _MainTex ("Incoming", 2D) = "black" {}
        _Origin ("Origin (uv)", Vector) = (0.5, 0.5, 0, 0)
        _Radius ("Front radius", Float) = 0
        _Soft ("Front softness", Float) = 0.08
        _TimeBlend ("Silhouette blend", Range(0,1)) = 0
        _Q01 ("Quad p0 p1", Vector) = (0,0,0,0)
        _Q23 ("Quad p2 p3", Vector) = (0,0,0,0)
        _Aspect ("Aspect", Float) = 1.777
        _Seed ("Seed", Float) = 0
        _EdgeTint ("Edge tint", Color) = (1, 0.93, 0.82, 0.10)
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Origin, _Q01, _Q23, _EdgeTint, _Color;
            float _Radius, _Soft, _TimeBlend, _Aspect, _Seed;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };

            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color * _Color; return o; }

            float hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float a = hash(i), b = hash(i + float2(1,0)), c = hash(i + float2(0,1)), d = hash(i + float2(1,1));
                float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }
            float fbm(float2 p) { float s = 0, a = 0.5; for (int k = 0; k < 4; k++) { s += a * vnoise(p); p *= 2.03; a *= 0.5; } return s; }

            float cross2(float2 a, float2 b) { return a.x * b.y - a.y * b.x; }
            float insideQuad(float2 p, float2 a, float2 b, float2 c, float2 d)
            {
                float s1 = cross2(b - a, p - a), s2 = cross2(c - b, p - b), s3 = cross2(d - c, p - c), s4 = cross2(a - d, p - d);
                bool pos = s1 >= 0 && s2 >= 0 && s3 >= 0 && s4 >= 0;
                bool neg = s1 <= 0 && s2 <= 0 && s3 <= 0 && s4 <= 0;
                return (pos || neg) ? 1.0 : 0.0;
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float4 col = tex2D(_MainTex, uv);
                float2 d = (uv - _Origin.xy) * float2(_Aspect, 1);
                float dist = length(d);
                float ang = atan2(d.y, d.x);
                // irregular, slowly folding front: radial distance perturbed by fbm in polar space
                float n = fbm(float2(ang * 1.6 + _Seed, dist * 3.0 - _Radius * 0.8)) * 0.42
                        + fbm(uv * 7.0 + _Seed * 3.1) * 0.10;
                float field = dist + n * saturate(_Radius * 2.5) - 0.06;
                float a = 1.0 - smoothstep(_Radius - _Soft, _Radius, field);
                // a faint warm rim on the advancing edge (paper-in-light, never a white flash)
                float rim = smoothstep(_Radius - _Soft * 2.0, _Radius - _Soft, field) * (1 - smoothstep(_Radius - _Soft, _Radius + _Soft * 0.5, field));
                float inQ = insideQuad(uv, _Q01.xy, _Q01.zw, _Q23.xy, _Q23.zw);
                a = lerp(a, _TimeBlend, inQ);
                col.rgb = lerp(col.rgb, col.rgb * _EdgeTint.rgb + _EdgeTint.a * 0.25, rim * _EdgeTint.a * (1 - inQ));
                col.a = saturate(a) * i.color.a;
                return col;
            }
            ENDCG
        }
    }
}
