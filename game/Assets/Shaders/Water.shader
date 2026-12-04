Shader "Beets/Water"
{
    Properties { _Shallow ("Shallow", Color) = (0.25,0.85,0.85,1) _Deep ("Deep", Color) = (0.03,0.28,0.62,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-50" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "BeetsCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Deep;
            CBUFFER_END
            struct V { float4 p:SV_POSITION; float3 w:TEXCOORD0; half fog:TEXCOORD1; };
            V vert(float4 p:POSITION) { V o; o.w = TransformObjectToWorld(p.xyz); o.p = TransformWorldToHClip(o.w); o.fog = ComputeFogFactor(o.p.z); return o; }
            half4 frag(V i):SV_Target
            {
                float2 uv = i.p.xy / _ScaledScreenParams.xy;
                float sceneZ = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams), z = i.p.w;
                float3 vd = GetWorldSpaceViewDir(i.w); float3 v = normalize(vd);
                float depth = max(0, sceneZ - z) * saturate(v.y * 2 + 0.15);
                float2 q = i.w.xz;
                half a = SAMPLE_TEXTURE2D(_BeetNoise, sampler_BeetNoise, q * 0.035 + _Time.y * 0.012).r, b = SAMPLE_TEXTURE2D(_BeetNoise, sampler_BeetNoise, q * 0.052 - _Time.y * float2(0.016, 0.009)).g;
                half3 n = normalize(half3((a - b) * 0.55, 1, (a + b - 1) * 0.55));
                half3 c = lerp(_Shallow.rgb, _Deep.rgb, smoothstep(0, 5.5, depth));
                half f = pow(1 - saturate(dot(v, n)), 4);
                c = lerp(c, half3(0.45, 0.78, 1.0), f * 0.6);
                Light L = GetMainLight(TransformWorldToShadowCoord(i.w), i.w, half4(1, 1, 1, 1));
                c *= 0.55 + 0.5 * L.shadowAttenuation;
                c += L.color * pow(saturate(dot(n, normalize(L.direction + v))), 220) * 2.5 * L.shadowAttenuation;
                half band = smoothstep(0.60, 0.64, a * 0.6 + b * 0.5) * 0.14;
                half edge = depth * 1.1 + (a - 0.5) * 1.1;
                half foam = smoothstep(0.55, 0.42, edge) + smoothstep(0.10, 0.04, abs(frac(edge * 0.8 - _Time.y * 0.16) - 0.5)) * smoothstep(1.9, 0.5, edge) * 0.65;
                c = lerp(c, half3(1, 1, 1) * (0.6 + 0.4 * L.shadowAttenuation), saturate(foam + band));
                return half4(MixFog(c, i.fog), saturate(0.55 + depth * 0.4 + foam));
            }
            ENDHLSL
        }
    }
}
