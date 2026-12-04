Shader "Beets/Flow"
{
    // Small water: the surface in a fountain bowl and the stream that fills it.
    Properties { _Tint ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "BeetsCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            struct V { float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; half4 c:COLOR; float3 l:TEXCOORD2; half fog:TEXCOORD3; };
            struct A { float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.c = half4(Srgb(i.c.rgb), i.c.a); o.l = i.p.xyz; o.fog = ComputeFogFactor(o.p.z); return o; }
            half4 frag(V i):SV_Target
            {
                half3 n = normalize(i.n), v = normalize(GetWorldSpaceViewDir(i.w));
                half3 c = i.c.rgb * _Tint.rgb; half a = 0.86;
                half flat = smoothstep(0.6, 0.8, n.y);
                // rings spreading from where the stream lands
                float2 q = i.l.xz - float2(0, -0.285); float d = length(q);
                half ring = sin(d * 46 - _Time.y * 9) * exp(-d * 4.2);
                half nz = SAMPLE_TEXTURE2D(_BeetNoise, sampler_BeetNoise, i.w.xz * 0.35 + _Time.y * 0.05).r - 0.5;
                half3 m = normalize(half3(q.x / max(d, 0.01) * ring * 0.35 + nz * 0.25, 1, q.y / max(d, 0.01) * ring * 0.35 + nz * 0.2));
                half st = SAMPLE_TEXTURE2D(_BeetNoise, sampler_BeetNoise, float2(atan2(n.x, n.z) * 0.35, i.w.y * 0.9 + _Time.y * 1.5)).r;
                n = normalize(lerp(n, m, flat));
                half f = pow(1 - saturate(dot(n, v)), 3);
                c = lerp(c, half3(1, 1, 1), (1 - flat) * smoothstep(0.45, 0.75, st) * 0.7);
                c = c * 0.75 + EnvSky(reflect(-v, n)) * (0.25 + f * 0.6);
                c += flat * smoothstep(0.35, 0.9, ring) * 0.5;
                Light L = GetMainLight();
                c += L.color * pow(saturate(dot(n, normalize(L.direction + v))), 90) * 1.2 * (1 - _BeetCave);
                a = lerp(0.72 + st * 0.25, 0.84 + f * 0.16, flat) * _Tint.a;
                return half4(MixFog(c, i.fog), a);
            }
            ENDHLSL
        }
    }
}
