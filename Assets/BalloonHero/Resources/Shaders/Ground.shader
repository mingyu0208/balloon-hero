// 끝없는 땅. 월드 좌표로 무늬를 그려서 판이 주인공을 따라다녀도 티가 나지 않는다.
Shader "BalloonHero/Ground"
{
    Properties
    {
        _A ("Color A", Color) = (0.3, 0.6, 0.2, 1)
        _B ("Color B", Color) = (0.4, 0.7, 0.3, 1)
        _Line ("Line color", Color) = (1, 0.4, 0.1, 1)
        _Tile ("Stone tiles", Range(0, 1)) = 0
        _Crack ("Glowing cracks", Range(0, 1)) = 0
        _Ripple ("Sand ripples", Range(0, 1)) = 0
        _Sparkle ("Sparkles", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "Studio.cginc"
            #include "World.cginc"
            float4 _A, _B, _Line;
            float _Tile, _Crack, _Ripple, _Sparkle;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; UNITY_SHADOW_COORDS(1) };
            struct appdata { float4 vertex : POSITION; };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.w = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.w, 1));
                UNITY_TRANSFER_SHADOW(o, o.w);
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.w.xz;
                float dist = length(i.w - _WorldSpaceCameraPos), near = saturate(1.0 - dist / 26.0);
                float big = vnoise(float3(p * 0.09, 1.0)), mid = vnoise(float3(p * 0.55, 2.0));
                float3 c = lerp(_A.rgb, _B.rgb, smoothstep(-0.35, 0.45, big + 0.4 * mid));
                // 흙이 드러난 자리와 잔무늬
                float patch = smoothstep(0.30, 0.62, vnoise(float3(p * 0.21, 21.0)) + 0.35 * mid);
                c = lerp(c, lerp(_A.rgb, float3(0.52, 0.42, 0.30) * (0.5 + _A.rgb), 0.55), patch * 0.55 * (1.0 - _Tile));
                float2 g = p * 3.1;
                float a = vnoise(float3(g, 3.0)), ax = vnoise(float3(g + float2(0.18, 0), 3.0)), ay = vnoise(float3(g + float2(0, 0.18), 3.0));
                c *= 1.0 + near * (0.10 * a + 0.12 * vnoise(float3(p * 9.0, 6.0)));
                float3 n = normalize(float3(-(ax - a) * 1.1 * near, 1, -(ay - a) * 1.1 * near));
                float wave = sin(p.x * 3.2 + p.y * 1.1 + mid * 3.0);
                n = normalize(n + float3(wave * 0.12 * _Ripple * near, 0, 0));
                c *= 1.0 + 0.07 * wave * _Ripple * near;

                float2 q = p / float2(2.4, 2.4);
                q.x += 0.5 * fmod(abs(floor(q.y)), 2.0);
                float2 f = abs(frac(q) - 0.5), fw = fwidth(q) + 0.004;
                float2 l = smoothstep(0.478 - fw, 0.482 + fw * 0.3, f);
                float tone = hash31(float3(floor(q), 4.0));
                c *= lerp(1.0, (0.86 + 0.26 * tone) * (1.0 - 0.5 * max(l.x, l.y)), _Tile);

                float3 v = normalize(i.w - _WorldSpaceCameraPos);
                UNITY_LIGHT_ATTENUATION(shadow, i, i.w);
                shadow *= cloudShadow(i.w);
                float3 o = litColor(c, n, v, shadow, 0.0);

                float vein = abs(vnoise(float3(p * 0.33, 7.0)) + 0.35 * mid);
                float hot = smoothstep(0.075, 0.0, vein);
                o = lerp(o, _Line.rgb * (1.0 + 0.25 * sin(_Time.y * 1.7 + p.x + p.y)), hot * _Crack);
                o += _Line.rgb * smoothstep(0.28, 0.0, vein) * 0.22 * _Crack;

                float2 sp = p * 3.0, sc = floor(sp);
                float r = hash31(float3(sc, 5.0));
                o += step(0.955, r) * smoothstep(0.22, 0.0, length(frac(sp) - 0.5)) * near * _Sparkle * (0.5 + 0.5 * sin(_Time.y * 3.0 + r * 400.0));
                return float4(applyFog(o, i.w), 1);
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata_base v) { v2f o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
