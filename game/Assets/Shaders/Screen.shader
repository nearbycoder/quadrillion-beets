Shader "Beets/Screen"
{
    // Robot face, drawn with distance fields. _Mood: 0 off, 1 idle, 2 happy, 3 angry, 4 surprised, 5 broken
    Properties { _Mood ("Mood", Float) = 5 _Blink ("Blink offset", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "BeetsCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Mood, _Blink;
            CBUFFER_END
            struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(float4 p:POSITION, float2 uv:TEXCOORD0) { V o; o.p = TransformObjectToHClip(p.xyz); o.uv = uv; return o; }
            float box(float2 p, float2 b, float r) { float2 q = abs(p) - b + r; return length(max(q, 0)) + min(max(q.x, q.y), 0) - r; }
            float seg(float2 p, float2 a, float2 b) { float2 pa = p - a, ba = b - a; return length(pa - ba * saturate(dot(pa, ba) / dot(ba, ba))); }
            half4 frag(V i):SV_Target
            {
                float2 p = (i.uv - 0.5) * float2(1.6, 1); float m = _Mood; float2 e = float2(abs(p.x) - 0.28, p.y - 0.08);
                float bl = frac(_Time.y * 0.23 + _Blink) > 0.965 ? 0.12 : 1; float d;
                if (m < 0.5) d = 1;
                else if (m < 1.5) { d = box(e, float2(0.055, 0.17 * bl), 0.05); d = min(d, box(p - float2(0, -0.28), float2(0.09, 0.018), 0.018)); }
                else if (m < 2.5) { d = min(seg(e, float2(-0.11, -0.05), float2(0, 0.09)), seg(e, float2(0, 0.09), float2(0.11, -0.05))) - 0.028; d = min(d, abs(length(p - float2(0, -0.2)) - 0.13) < 0.026 && p.y < -0.22 ? -0.01 : 1); }
                else if (m < 3.5) { d = box(e + float2(0, 0.03), float2(0.08, 0.09), 0.04); d = max(d, -(0.08 - (e.y + 0.03) + (-e.x) * -0.7)) ; d = min(d, seg(float2(abs(p.x), p.y), float2(0, -0.25), float2(0.13, -0.33)) - 0.022); }
                else if (m < 4.5) { d = box(e, float2(0.06, 0.2), 0.06); d = min(d, abs(length(p - float2(0, -0.27)) - 0.07) - 0.022); }
                else { d = min(seg(e, float2(-0.09, -0.09), float2(0.09, 0.09)), seg(e, float2(-0.09, 0.09), float2(0.09, -0.09))) - 0.025; d = min(d, seg(p, float2(-0.1, -0.27), float2(0.1, -0.31)) - 0.02); d += frac(_Time.y * 1.7 + _Blink) > 0.86 ? 0.5 : 0; }
                float f = smoothstep(0.012, -0.008, d), glow = exp(-max(d, 0) * 14) * 0.28;
                half3 k = m > 2.5 && m < 3.5 ? half3(1.0, 0.22, 0.05) : m > 4.5 ? half3(0.65, 0.85, 0.1) : half3(0.55, 1.0, 0.12);
                half3 c = half3(0.012, 0.03, 0.022) + k * (f * 2.2 + glow) * (0.86 + 0.14 * sin(i.uv.y * 190));
                return half4(c * smoothstep(0.72, 0.35, length(p * float2(0.62, 1))), 1);
            }
            ENDHLSL
        }
        UsePass "Beets/Prop/ShadowCaster"
        UsePass "Beets/Prop/DepthOnly"
    }
}
