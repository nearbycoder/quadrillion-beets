Shader "Beets/Foliage"
{
    Properties { _Leaf ("Leaf cluster", 2D) = "white" {} _Cut ("Cutoff", Range(0,1)) = 0.35 _Sway ("Sway", Float) = 0.12 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #pragma multi_compile_local_vertex _ _COMBINED_SWAY
        #include "BeetsCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half _Cut, _Sway;
        CBUFFER_END
        TEXTURE2D(_Leaf); SAMPLER(sampler_Leaf);
        struct A { float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; half3 c:COLOR; float2 uv:TEXCOORD2; half fog:TEXCOORD3; };
        struct VD { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
        float3 FoliagePos(A i, bool cheapWind)
        {
            float3 w = TransformObjectToWorld(i.p.xyz);
        #if defined(_COMBINED_SWAY)
            float h = i.c.a;
        #else
            float h = saturate(i.p.y * 0.3);
        #endif
            float g = cheapWind ? sin(_Time.y * 2.1 + w.x * 0.5 + w.z * 0.5) * 0.35 : WindAt(w);
            w.xz += _BeetWind.xy * g * _Sway * h;
            w.y += sin(_Time.y * 3 + i.uv.x * 5 + w.x * 2 + w.z) * 0.035;
            return w;
        }
        V Base(A i)
        {
            V o; UNITY_SETUP_INSTANCE_ID(i);
            o.w = FoliagePos(i, false);
            o.n = TransformObjectToWorldNormal(i.n); o.p = TransformWorldToHClip(o.w); o.c = Srgb(i.c.rgb); o.uv = i.uv; o.fog = ComputeFogFactor(o.p.z);
            return o;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            AlphaToMask On
            HLSLPROGRAM
            #pragma vertex Base
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            half4 frag(V i):SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_Leaf, sampler_Leaf, i.uv);
                half a = saturate((t.a - _Cut) / max(fwidth(t.a), 0.001) + 0.5);
                clip(a - 0.05);
                half3 alb = i.c * (t.r * 1.55 + 0.22);
                half3 c = BeetLight(i.w, i.p, normalize(i.n), alb, saturate(0.55 + t.r * 0.7), 0.55, 0, normalize(GetWorldSpaceViewDir(i.w)));
                return half4(MixFog(c, i.fog), a);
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
            VD vert(A i) { VD o; UNITY_SETUP_INSTANCE_ID(i); o.p = ShadowPos(FoliagePos(i, true), _LightDirection); o.uv = i.uv; return o; }
            half4 frag(VD i):SV_Target { clip(SAMPLE_TEXTURE2D(_Leaf, sampler_Leaf, i.uv).a - _Cut); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            VD vert(A i) { VD o; UNITY_SETUP_INSTANCE_ID(i); o.p = TransformWorldToHClip(FoliagePos(i, true)); o.uv = i.uv; return o; }
            half frag(VD i):SV_Target { clip(SAMPLE_TEXTURE2D(_Leaf, sampler_Leaf, i.uv).a - _Cut); return i.p.z; }
            ENDHLSL
        }
    }
}
