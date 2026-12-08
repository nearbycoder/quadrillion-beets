Shader "Beets/Plants"
{
    // Beets, grass and flowers: drawn procedurally from a GPU buffer, tens of thousands at once.
    Properties { [Toggle(_IS_GRASS)] _IsGrass ("Grass", Float) = 0 _Sway ("Sway", Float) = 0.2 _FadeFar ("Fade distance", Float) = 60 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        Cull Off
        HLSLINCLUDE
        #pragma target 3.5
        #pragma shader_feature_local _IS_GRASS
        #include "BeetsCommon.hlsl"
        struct Plant { float3 pos; float scale; float4 rot; };
    #if defined(SHADER_API_GLES3)
        // The web has no structured buffers, so instances come from a float texture, two texels each.
        #define PLANT_TEX 1
        TEXTURE2D_FLOAT(_PlantTex);
        Plant GetPlant(uint k)
        {
            Plant b; int2 t = int2((k & 511u) * 2u, k >> 9);
            float4 a = LOAD_TEXTURE2D_LOD(_PlantTex, t, 0);
            b.pos = a.xyz; b.scale = a.w; b.rot = LOAD_TEXTURE2D_LOD(_PlantTex, t + int2(1, 0), 0);
            return b;
        }
    #else
        StructuredBuffer<Plant> _Plants;
        StructuredBuffer<uint> _Visible;
        Plant GetPlant(uint k) { return _Plants[_Visible[k]]; }
    #endif
        CBUFFER_START(UnityPerMaterial)
            float _IsGrass, _Sway, _FadeFar;
        CBUFFER_END
        float _BeetVision; float4 _BeetHotPos; float3 _PlayerPos; int _Offset;
        struct A { float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR; uint id:SV_InstanceID; };
        struct V { float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; half4 c:COLOR; half3 x:TEXCOORD2; };
        float3 QRot(float4 q, float3 v) { float3 t = 2 * cross(q.xyz, v); return v + q.w * t + cross(q.xyz, t); }
        float3 WorldPos(Plant b, float3 lp, float alpha, bool cheapWind, out float outScale)
        {
            float s = b.scale;
            float3 w = b.pos;
        #if defined(_IS_GRASS)
            s *= 1 - smoothstep(_FadeFar * 0.62, _FadeFar, distance(w.xz, _PlayerPos.xz));
        #endif
            outScale = s;
            if (s <= 0.001) return w;
            w += QRot(b.rot, lp * s);
            if (alpha > 0.001)
            {
                float upright = saturate(1 - 2 * (b.rot.x * b.rot.x + b.rot.z * b.rot.z));
                float windVal = cheapWind ? sin(_Time.y * 2.1 + b.pos.x * 0.7 + b.pos.z * 0.5) * 0.35 : WindAt(b.pos);
                float g = windVal * alpha * _Sway * upright;
                w.xz += _BeetWind.xy * g; w.y -= abs(g) * 0.25;
                // plants part around the player
                float2 d = w.xz - _PlayerPos.xz;
                float d2 = dot(d, d);
                if (d2 < 1.21)
                {
                    float dl = sqrt(d2) + 1e-3;
                    float near = saturate(1 - dl / 1.1) * alpha * upright * step(abs(w.y - _PlayerPos.y), 2.2);
                    w.xz += d / dl * near * 0.42; w.y -= near * 0.16;
                }
            }
            return w;
        }
        V Base(A i)
        {
            V o;
            Plant b = GetPlant(i.id + (uint)_Offset);
            float s;
            float3 w = WorldPos(b, i.p.xyz, i.c.a, false, s);
            if (s <= 0.001)
            {
                o.p = float4(0, 0, 0, 0); o.w = w; o.n = half3(0, 1, 0); o.c = 0; o.x = 0;
                return o;
            }
            o.w = w;
            half leaf = saturate(i.c.a * 3);
            float3 n = QRot(b.rot, i.n);
        #if defined(_IS_GRASS)
            o.n = normalize(lerp(n, float3(0, 1, 0) + n * 0.35, 0.9));
        #else
            o.n = normalize(lerp(n, float3(0, 1, 0) + n * 0.35, leaf * 0.6));
        #endif
            o.p = TransformWorldToHClip(w);
            float rnd = frac(sin(dot(b.pos.xz, float2(12.9898, 78.233))) * 43758.5453);
            o.c = half4(Srgb(i.c.rgb) * (0.86 + rnd * 0.28), i.c.a);
        #if defined(_IS_GRASS)
            o.x = half3(ComputeFogFactor(o.p.z), leaf, 0);
        #else
            o.x = half3(ComputeFogFactor(o.p.z), leaf, _BeetHotPos.w > 0.5 && distance(b.pos, _BeetHotPos.xyz) < 0.02 ? 1 : 0);
        #endif
            return o;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Base
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            half4 frag(V i, half face:VFACE):SV_Target
            {
                half3 n = normalize(i.n); half3 v = normalize(GetWorldSpaceViewDir(i.w));
                half3 alb = i.c.rgb;
            #if defined(_IS_GRASS)
                half nz = SAMPLE_TEXTURE2D(_BeetNoise, sampler_BeetNoise, i.w.xz * 0.013).r;
                alb *= lerp(half3(0.68, 0.9, 0.75), half3(1.0, 1.02, 0.9), nz);
                half ao = saturate(0.55 + i.c.a * 0.6);
                half3 c = BeetLight(i.w, i.p, n, alb, ao, 0.5h, 0, v);
            #else
                half ao = lerp(1, saturate(0.42 + i.c.a * 0.85), i.x.y);
                half tr = i.x.y * 0.5;
                half3 c = BeetLight(i.w, i.p, n, alb, ao, tr, (1 - i.x.y) * 0.3, v);
                half f = pow(1 - saturate(dot(n, v)), 3);
                c += EnvSky(reflect(-v, n)) * (0.03 + f * 0.22) * (1 - i.x.y) * ao;
                c += i.x.z * (half3(0.5, 0.22, 0.1) * (0.35 + 0.25 * sin(_Time.y * 7)));
                if (_BeetVision > 0)
                {
                    half ring = saturate(1 - abs(distance(i.w, _PlayerPos) - frac(_Time.y * 0.5) * 34) * 0.5);
                    c += (half3(1.0, 0.16, 0.5) * (0.35 + ring)) * _BeetVision;
                }
            #endif
                return half4(MixFog(c, i.x.x), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(A i):SV_POSITION
            {
                Plant b = GetPlant(i.id + (uint)_Offset);
                float s;
                float3 w = WorldPos(b, i.p.xyz, i.c.a, true, s);
                return s <= 0.001 ? float4(0, 0, 0, 0) : ShadowPos(w, _LightDirection);
            }
            half4 frag():SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(A i):SV_POSITION
            {
                Plant b = GetPlant(i.id + (uint)_Offset);
                float s;
                float3 w = WorldPos(b, i.p.xyz, i.c.a, true, s);
                return s <= 0.001 ? float4(0, 0, 0, 0) : TransformWorldToHClip(w);
            }
            half frag(float4 p:SV_POSITION):SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
