Shader "BalloonHero/Latex"
{
    Properties
    {
        _Color ("Color", Color) = (0.05, 0.35, 1, 1)
        _Pole ("Hit direction (object)", Vector) = (0, 0, -1, 0)
        _Peel ("Peel 0..pi", Float) = 0
        _Seed ("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Studio.cginc"
            #include "World.cginc"

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Color)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Pole)
                UNITY_DEFINE_INSTANCED_PROP(float, _Peel)
                UNITY_DEFINE_INSTANCED_PROP(float, _Seed)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float4 vertex = v.vertex;
                float3 normal = v.normal;
                float peel = UNITY_ACCESS_INSTANCED_PROP(Props, _Peel), seed = UNITY_ACCESS_INSTANCED_PROP(Props, _Seed);
                float3 pole = normalize(UNITY_ACCESS_INSTANCED_PROP(Props, _Pole).xyz);
                float3 p = peelLatex(vertex.xyz, pole, peel, seed);
                float3 n = normal;
                if (peel > 0.0)
                {
                    float3 a = normalize(cross(normal, abs(normal.y) > 0.9 ? float3(1, 0, 0) : float3(0, 1, 0)));
                    float3 b = cross(normal, a);
                    float e = 0.03;
                    float3 pa = peelLatex(vertex.xyz + a * e, pole, peel, seed) - p;
                    float3 pb = peelLatex(vertex.xyz + b * e, pole, peel, seed) - p;
                    float3 m = cross(pa, pb);
                    float l = length(m);
                    if (l > 1e-6) n = m / l;
                    if (dot(n, p) < 0.0) n = -n;
                }
                o.w = mul(unity_ObjectToWorld, float4(p, 1)).xyz;
                o.n = mul((float3x3)unity_ObjectToWorld, n);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.w, 1));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 tone = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
                float peel = UNITY_ACCESS_INSTANCED_PROP(Props, _Peel);
                float3 v = toStudio(normalize(i.w - _WorldSpaceCameraPos));
                float3 n = toStudio(normalize(i.n));
                if (dot(n, v) > 0.0) n = -n;
                float3 refl = studio(reflect(v, n)) * schlick(v, n) * 0.6;
                refl += studio(reflect(v, n)) * 0.16;
                // 물이 든 상태: 색유리 구슬처럼 빛이 통과
                float facing = saturate(-dot(v, n));
                float3 full = tint(throughWater(v, n), tone.rgb * 1.1 + 0.05) + tone.rgb * (0.10 + 0.42 * facing * facing);
                // 찢어진 상태: 빛이 비치는 고무
                float up = n.y * 0.5 + 0.5;
                float3 rubber = tone.rgb * (0.45 + 0.55 * up) + 0.10 * tone.rgb * saturate(1.0 - facing);
                float3 c = lerp(full, rubber, saturate(peel * 1.6)) + refl;
                c = filmic(c);
                // 햇빛 쪽은 밝게, 반대쪽은 어둡게 해서 둥근 느낌을 살리고 또렷한 반짝임을 얹는다
                float3 wn = normalize(i.n), wv = normalize(i.w - _WorldSpaceCameraPos);
                if (dot(wn, wv) > 0.0) wn = -wn;
                c *= 0.78 + 0.34 * smoothstep(-0.5, 0.9, dot(wn, _SunDir));
                c += tone.rgb * 0.35 * pow(1.0 - saturate(-dot(wn, wv)), 3.0) * saturate(wn.y + 0.5);
                c += _SunCol * pow(saturate(dot(wn, normalize(_SunDir - wv))), 140.0) * 0.7;
                return float4(applyFog(c, i.w), 1);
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
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata_base v) { v2f o; UNITY_SETUP_INSTANCE_ID(v); TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
