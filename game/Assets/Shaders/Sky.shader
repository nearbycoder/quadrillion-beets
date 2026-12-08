Shader "Beets/Sky"
{
    Properties { _Top ("Top", Color) = (0.06,0.36,0.86,1) _Mid ("Mid", Color) = (0.22,0.66,0.97,1) _Hor ("Horizon", Color) = (0.74,0.93,1,1)
                 _Cloud ("Clouds", Color) = (1,1,1,1) _Shade ("Cloud shade", Color) = (0.60,0.74,0.93,1) }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "BeetsCommon.hlsl"
            half4 _Top, _Mid, _Hor, _Cloud, _Shade;
            struct V { float4 p:SV_POSITION; float3 d:TEXCOORD0; };
            V vert(float4 p:POSITION) { V o; o.p = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            float cl(float2 u)
            {
                float a = SAMPLE_TEXTURE2D_LOD(_BeetNoise, sampler_BeetNoise, u * 0.11, 0).a;
                float b = SAMPLE_TEXTURE2D_LOD(_BeetNoise, sampler_BeetNoise, u * 0.36 + 0.2, 0).r;
                float c = SAMPLE_TEXTURE2D_LOD(_BeetNoise, sampler_BeetNoise, u * 1.1, 0).g;
                return a * 0.62 + b * 0.36 + c * 0.13;
            }
            half4 frag(V i):SV_Target
            {
                if (_BeetCave >= 0.99) return half4(0.012, 0.01, 0.012, 1);
                float3 d = normalize(i.d); float y = max(d.y, 0);
                half3 c = lerp(_Hor.rgb, _Mid.rgb, smoothstep(0, 0.22, y)); c = lerp(c, _Top.rgb, smoothstep(0.15, 0.85, y));
                float3 L = normalize(_MainLightPosition.xyz);
                UNITY_BRANCH if (d.y > 0.015)
                {
                    float2 u = d.xz / (y + 0.16) * 0.9 + _Time.y * 0.004;
                    float k = cl(u);
                    float m = smoothstep(0.585, 0.635, k) * smoothstep(0.015, 0.12, d.y);
                    UNITY_BRANCH if (m > 0.001)
                    {
                        float s = cl(u + L.xz * 0.10);
                        half3 cc = lerp(_Cloud.rgb, _Shade.rgb, smoothstep(-0.02, 0.07, s - 0.60) * 0.85);
                        c = lerp(c, cc, m * 0.96);
                    }
                }
                float sd = saturate(dot(d, L)); c += half3(1, 0.85, 0.55) * (pow(sd, 900) * 4 + pow(sd, 24) * 0.14);
                c = lerp(c, half3(0.012, 0.01, 0.012), _BeetCave);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
