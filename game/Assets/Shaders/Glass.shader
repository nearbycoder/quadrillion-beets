Shader "Beets/Glass"
{
    Properties { _Tint ("Tint", Color) = (0.7,0.95,1,0.28) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "BeetsCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            struct A { float4 p:POSITION; float3 n:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.w = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.p = TransformWorldToHClip(o.w); return o; }
            half4 frag(V i):SV_Target
            {
                half3 v = normalize(GetWorldSpaceViewDir(i.w)), n = normalize(i.n); Light L = GetMainLight();
                half f = pow(1 - abs(dot(n, v)), 2.5); half s = pow(saturate(dot(n, normalize(L.direction + v))), 120);
                return half4(_Tint.rgb * (0.6 + f) + s, saturate(_Tint.a + f * 0.5 + s));
            }
            ENDHLSL
        }
    }
}
