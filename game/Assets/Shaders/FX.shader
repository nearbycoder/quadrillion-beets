Shader "Beets/FX"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} _Tint ("Tint", Color) = (1,1,1,1) _Boost ("Boost", Float) = 1 _Soft ("Soft edge, metres", Float) = 0 [Enum(One,1,SrcAlpha,5)] _Src ("Src", Float) = 5 [Enum(One,1,OneMinusSrcAlpha,10)] _Dst ("Dst", Float) = 10 [Enum(UnityEngine.Rendering.CompareFunction)] _ZT ("ZTest", Float) = 4 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend [_Src] [_Dst] ZWrite Off Cull Off ZTest [_ZT]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "BeetsCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint; float _Boost, _Soft, _Src, _Dst, _ZT;
            CBUFFER_END
            struct V { float4 p:SV_POSITION; half4 c:COLOR; float2 uv:TEXCOORD0; float eye:TEXCOORD1; };
            V vert(float4 p:POSITION, half4 c:COLOR, float2 uv:TEXCOORD0) { V o; o.p = TransformObjectToHClip(p.xyz); o.c = c; o.uv = uv; o.eye = -TransformWorldToView(TransformObjectToWorld(p.xyz)).z; return o; }
            half4 frag(V i):SV_Target { half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Tint * i.c; t.rgb *= _Boost; if (_Soft > 0) { float scene = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.p)), _ZBufferParams); t.a *= saturate((scene - i.eye) / _Soft) * saturate((i.eye - .4) / 1.2); } return t; }
            ENDHLSL
        }
    }
}
