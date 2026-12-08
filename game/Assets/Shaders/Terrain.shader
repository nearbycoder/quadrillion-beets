Shader "Beets/Terrain"
{
    Properties { _Splat ("Splat", 2D) = "black" {} _Ground ("Ground detail", 2D) = "gray" {} _Rock ("Rock", 2D) = "gray" {} _Rect ("World rect", Vector) = (-150,-300,480.5,450.5) _CaveMode ("Cave", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "BeetsCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Rect; float _CaveMode;
        CBUFFER_END
        TEXTURE2D(_Splat); SAMPLER(sampler_Splat); TEXTURE2D(_Ground); SAMPLER(sampler_Ground); TEXTURE2D(_Rock); SAMPLER(sampler_Rock);
        struct A { float4 p:POSITION; float3 n:NORMAL; };
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            struct V { float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; half fog:TEXCOORD2; };
            V vert(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.p = TransformWorldToHClip(o.w); o.fog = ComputeFogFactor(o.p.z); return o; }
            half4 frag(V i):SV_Target
            {
                half3 n = normalize(i.n);
                float2 uv = (i.w.xz - _Rect.xy) / _Rect.zw;
                half4 nz = SAMPLE_TEXTURE2D(_BeetNoise, sampler_BeetNoise, i.w.xz * 0.011);
                half4 nf = SAMPLE_TEXTURE2D(_BeetNoise, sampler_BeetNoise, i.w.xz * 0.13);
                half4 s = SAMPLE_TEXTURE2D(_Splat, sampler_Splat, uv + (nf.rg - 0.5) * 0.0032);
                half4 g = SAMPLE_TEXTURE2D(_Ground, sampler_Ground, i.w.xz * 0.14);
                half4 g2 = SAMPLE_TEXTURE2D(_Ground, sampler_Ground, i.w.xz * 0.031 + 0.3);
                half e = (g.r - 0.5) * 0.5;
                half3 grass = lerp(half3(0.115, 0.36, 0.035), half3(0.34, 0.57, 0.06), saturate(nz.r * 0.7 + nf.g * 0.35 + (g2.r - 0.5)));
                grass *= 0.62 + g.r * 0.75;
                half3 soil = lerp(half3(0.155, 0.062, 0.028), half3(0.30, 0.135, 0.06), saturate(g.g * 1.3 - 0.25 + (g2.g - 0.5)));
                half3 path = lerp(half3(0.30, 0.20, 0.12), half3(0.60, 0.47, 0.33), saturate((g.b - 0.36) * 3.2));
                half3 sand = half3(0.83, 0.62, 0.29) * (0.6 + g.a * 0.8);
                bool cave = i.w.y < -15;
                half rockMix = cave ? smoothstep(0.86h, 0.70h, n.y + (nf.r - 0.5h) * 0.2h)
                                    : smoothstep(0.80h, 0.70h, n.y + (nf.r - 0.5h) * 0.16h + (g.r - 0.5h) * 0.18h);
                half3 alb;
                if (cave)
                {
                    half3 floorc = lerp(half3(0.16, 0.10, 0.10), half3(0.40, 0.27, 0.22), saturate(g.b * 1.4 - 0.2 + (nz.r - 0.5) * 0.6));
                    alb = lerp(floorc, soil * 1.15, smoothstep(0.28, 0.58, s.r + e));
                }
                else
                {
                    alb = grass;
                    alb = lerp(alb, sand, smoothstep(0.35, 0.6, s.b + e));
                    alb = lerp(alb, path, smoothstep(0.32, 0.62, s.g + e));
                    alb = lerp(alb, soil, smoothstep(0.28, 0.58, s.r + e));
                }
                // cliffs get their rock from the side, or it would smear down the slope; skip all 4 rock taps on flat ground
                UNITY_BRANCH if (rockMix > 0.001h)
                {
                    half2 sw = pow(abs(n.xz), 3); sw /= (sw.x + sw.y + 1e-3);
                    half rt = SAMPLE_TEXTURE2D(_Rock, sampler_Rock, i.w.zy * 0.17).r * sw.x + SAMPLE_TEXTURE2D(_Rock, sampler_Rock, i.w.xy * 0.17).r * sw.y;
                    half rl = SAMPLE_TEXTURE2D(_Rock, sampler_Rock, i.w.zy * 0.045 + 0.4).r * sw.x + SAMPLE_TEXTURE2D(_Rock, sampler_Rock, i.w.xy * 0.045 + 0.4).r * sw.y;
                    half strata = 0.5 + 0.5 * sin(i.w.y * 5.2 + rl * 9 + nz.g * 6);
                    half3 rock = lerp(half3(0.135, 0.14, 0.165), half3(0.50, 0.49, 0.50), saturate(rt * 0.95 + (rl - 0.5) * 0.9 + (strata - 0.5) * 0.16));
                    alb = lerp(alb, cave ? rock * half3(0.92, 0.80, 1.08) : rock, rockMix);
                }
                alb *= lerp(1, 0.55, saturate((0.5 - i.w.y) * 1.2) * step(-10, i.w.y));
                half3 c = BeetLight(i.w, i.p, n, alb, 1, 0, 0, normalize(GetWorldSpaceViewDir(i.w)));
                return half4(MixFog(c, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(A i):SV_POSITION { return ShadowPos(TransformObjectToWorld(i.p.xyz), TransformObjectToWorldNormal(i.n)); }
            half4 frag():SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(A i):SV_POSITION { return TransformObjectToHClip(i.p.xyz); }
            half frag(float4 p:SV_POSITION):SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
