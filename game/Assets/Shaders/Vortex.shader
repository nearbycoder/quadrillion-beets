Shader "Beets/Vortex"
{
    // The bottom of the well.
    Properties { _Tint ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "BeetsCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            struct V { float4 p:SV_POSITION; float2 l:TEXCOORD0; };
            V vert(float4 p:POSITION) { V o; o.p = TransformObjectToHClip(p.xyz); o.l = p.xz; return o; }
            half4 frag(V i):SV_Target
            {
                float r = length(i.l) / 1.3, a = atan2(i.l.y, i.l.x) / 6.28318;
                float s = a * 3 + 0.5 / (r + 0.18) + _Time.y * 0.5;
                half n1 = SAMPLE_TEXTURE2D(_BeetNoise, sampler_BeetNoise, float2(s * 0.3333, r * 0.35 - _Time.y * 0.22)).r;
                half arm = 0.5 + 0.5 * sin(s * 6.28318);
                half k = saturate(arm * 0.55 + n1 * 0.75 - r * 0.35);
                half3 c = lerp(half3(0.07, 0.01, 0.18), half3(0.42, 0.10, 1.0), k);
                c = lerp(c, half3(1.5, 0.7, 1.8), smoothstep(0.62, 1.0, k));
                c += half3(1.6, 1.3, 2.2) * pow(saturate(1 - r), 2.4) * 1.4;
                return half4(c * _Tint.rgb * _Tint.a, 1);
            }
            ENDHLSL
        }
    }
}
