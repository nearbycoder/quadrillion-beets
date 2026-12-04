Shader "Beets/Beam"
{
    // A soft column of light. Brightest where you look straight through it, gone at the top.
    Properties { _Tint ("Tint", Color) = (1,0.85,0.4,1) _Boost ("Boost", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "BeetsCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint; float _Boost;
            CBUFFER_END
            struct V { float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; };
            V vert(float4 p:POSITION, float3 n:NORMAL, float2 uv:TEXCOORD0) { V o; o.w = TransformObjectToWorld(p.xyz); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(n); o.uv = uv; return o; }
            half4 frag(V i):SV_Target
            {
                float3 v = GetWorldSpaceViewDir(i.w); half near = saturate((length(v) - 0.6) / 1.5); v = normalize(v);
                half3 n = normalize(i.n);
                half side = pow(abs(dot(normalize(half3(n.x, 0.001, n.z)), normalize(half3(v.x, 0.001, v.z)))), 2.2);
                half nz = SAMPLE_TEXTURE2D(_BeetNoise, sampler_BeetNoise, float2(i.uv.x * 2, i.uv.y * 0.5 - _Time.y * 0.12)).r;
                half fade = pow(saturate(1 - i.uv.y), 1.6) * smoothstep(0, 0.045, i.uv.y);
                return half4(_Tint.rgb * _Boost, _Tint.a * side * fade * (0.55 + nz * 0.9) * near);
            }
            ENDHLSL
        }
    }
}
