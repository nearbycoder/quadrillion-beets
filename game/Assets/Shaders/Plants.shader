Shader "Beets/Plants"
{
    // Beets, grass and flowers: drawn procedurally from a GPU buffer, tens of thousands at once.
    Properties { _IsGrass ("Grass", Float) = 0 _Sway ("Sway", Float) = 0.2 _FadeFar ("Fade distance", Float) = 60 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        Cull Off
        HLSLINCLUDE
        #pragma target 3.5
        #pragma multi_compile_vertex _ _PLANT_TEX
        #include "BeetsCommon.hlsl"
        struct Plant { float3 pos; float scale; float4 rot; };
    #if defined(SHADER_API_GLES3) || defined(_PLANT_TEX)
        // The web and some consoles have no structured buffers, so instances come from a float texture, two texels each.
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
        V Base(A i)
        {
            V o;
            Plant b = GetPlant(i.id + (uint)_Offset);
            float s = b.scale;
            float3 lp = i.p.xyz;
            float upright = saturate(1 - 2 * (b.rot.x * b.rot.x + b.rot.z * b.rot.z));
            float3 w = b.pos;
            if (_IsGrass > 0.5) s *= 1 - smoothstep(_FadeFar * 0.62, _FadeFar, distance(w.xz, _PlayerPos.xz));
            w += QRot(b.rot, lp * s);
            float g = WindAt(b.pos) * i.c.a * _Sway * upright;
            w.xz += _BeetWind.xy * g; w.y -= abs(g) * 0.25;
            // plants part around the player
            float2 d = w.xz - _PlayerPos.xz; float dl = length(d) + 1e-3;
            float near = saturate(1 - dl / 1.1) * i.c.a * upright * step(abs(w.y - _PlayerPos.y), 2.2);
            w.xz += d / dl * near * 0.42; w.y -= near * 0.16;
            o.w = w;
            half leaf = saturate(i.c.a * 3);
            float3 n = QRot(b.rot, i.n);
            o.n = normalize(lerp(n, float3(0, 1, 0) + n * 0.35, _IsGrass > 0.5 ? 0.9 : leaf * 0.6));
            o.p = TransformWorldToHClip(w);
            float rnd = frac(sin(dot(b.pos.xz, float2(12.9898, 78.233))) * 43758.5453);
            o.c = half4(Srgb(i.c.rgb) * (0.86 + rnd * 0.28), i.c.a);
            o.x = half3(ComputeFogFactor(o.p.z), leaf, _IsGrass < 0.5 && _BeetHotPos.w > 0.5 && distance(b.pos, _BeetHotPos.xyz) < 0.02 ? 1 : 0);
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
                half3 alb = i.c.rgb; half ao = lerp(1, saturate(0.42 + i.c.a * 0.85), i.x.y), tr = i.x.y * 0.5;
                if (_IsGrass > 0.5)
                {
                    half nz = SAMPLE_TEXTURE2D(_BeetNoise, sampler_BeetNoise, i.w.xz * 0.013).r;
                    alb *= lerp(half3(0.68, 0.9, 0.75), half3(1.0, 1.02, 0.9), nz); ao = saturate(0.55 + i.c.a * 0.6); tr = 0.5;
                }
                half3 c = BeetLight(i.w, i.p, n, alb, ao, tr, _IsGrass > 0.5 ? 0 : (1 - i.x.y) * 0.3, v);
                if (_IsGrass < 0.5) { half f = pow(1 - saturate(dot(n, v)), 3); c += EnvSky(reflect(-v, n)) * (0.03 + f * 0.22) * (1 - i.x.y) * ao; }
                c += i.x.z * (half3(0.5, 0.22, 0.1) * (0.35 + 0.25 * sin(_Time.y * 7)));
                if (_IsGrass < 0.5 && _BeetVision > 0)
                {
                    half ring = saturate(1 - abs(distance(i.w, _PlayerPos) - frac(_Time.y * 0.5) * 34) * 0.5);
                    c += (half3(1.0, 0.16, 0.5) * (0.35 + ring)) * _BeetVision;
                }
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
            V vert(A i) { V o = Base(i); o.p = ShadowPos(o.w, _LightDirection); return o; }
            half4 frag():SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex Base
            #pragma fragment frag
            half frag(V i):SV_Target { return i.p.z; }
            ENDHLSL
        }
    }
}
