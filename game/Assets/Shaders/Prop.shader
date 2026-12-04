Shader "Beets/Prop"
{
    Properties
    {
        _Detail ("Detail (0.5 neutral)", 2D) = "gray" {}
        _DetailAmt ("Detail amount", Range(0,2)) = 1
        _DetailScale ("Detail scale", Float) = 0.5
        _Tint ("Tint", Color) = (1,1,1,1)
        _Spec ("Specular", Range(0,1)) = 0
        _Metal ("Metal", Range(0,1)) = 0
        _Emit ("Emission", Float) = 0
        _Moss ("Moss on top", Range(0,1)) = 0
        [Toggle(_TRIPLANAR)] _Tri ("Triplanar", Float) = 0
        _Flash ("Flash", Color) = (0,0,0,0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]
        HLSLINCLUDE
        #include "BeetsCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Tint, _Flash; half _DetailAmt, _DetailScale, _Spec, _Metal, _Emit, _Moss, _Tri, _Cull;
        CBUFFER_END
        TEXTURE2D(_Detail); SAMPLER(sampler_Detail);
        struct A { float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _TRIPLANAR
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            struct V { float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; half4 c:COLOR; float2 uv:TEXCOORD2; half fog:TEXCOORD3; };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i);
                o.w = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n);
                o.p = TransformWorldToHClip(o.w); o.c = half4(Srgb(i.c.rgb), i.c.a); o.uv = i.uv; o.fog = ComputeFogFactor(o.p.z);
                return o;
            }
            half4 frag(V i, half face:VFACE):SV_Target
            {
                half3 n = normalize(i.n) * (face > 0 ? 1 : -1);
                half d;
            #if defined(_TRIPLANAR)
                half3 b = pow(abs(n), 4); b /= (b.x + b.y + b.z);
                float3 q = i.w * _DetailScale;
                d = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, q.zy).r * b.x + SAMPLE_TEXTURE2D(_Detail, sampler_Detail, q.xz).r * b.y + SAMPLE_TEXTURE2D(_Detail, sampler_Detail, q.xy).r * b.z;
            #else
                d = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, i.uv * _DetailScale).r;
            #endif
                half3 alb = i.c.rgb * _Tint.rgb * lerp(1, d * 2, _DetailAmt);
                half ao = i.c.a, tr = 0;
                if (_Moss > 0)
                {
                    half nz = SAMPLE_TEXTURE2D(_BeetNoise, sampler_BeetNoise, i.w.xz * 0.11).g;
                    half m = smoothstep(0.62, 0.74, n.y + (nz - 0.5) * 0.55) * _Moss;
                    half3 g = lerp(half3(0.13, 0.36, 0.03), half3(0.36, 0.62, 0.05), nz);
                    alb = lerp(alb, g * (0.75 + d * 0.5), m); tr = m * 0.15;
                    alb *= lerp(0.72, 1, saturate(i.c.a * 1.2));
                }
                half3 V_ = normalize(GetWorldSpaceViewDir(i.w));
                half3 c = BeetLight(i.w, i.p, n, alb, ao, tr, _Spec, V_);
                if (_Spec > 0.01) c = Shine(c, n, V_, alb, _Spec, _Metal, ao);
                c += i.c.rgb * _Emit * _Tint.rgb + _Flash.rgb * _Flash.a * (0.4 + pow(1 - saturate(dot(n, V_)), 2));
                return half4(MixFog(c, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            float4 vert(A i):SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return ShadowPos(TransformObjectToWorld(i.p.xyz), TransformObjectToWorldNormal(i.n)); }
            half4 frag():SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            float4 vert(A i):SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return TransformObjectToHClip(i.p.xyz); }
            half frag(float4 p:SV_POSITION):SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
