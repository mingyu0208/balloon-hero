// 둥글게 퍼지며 앞으로 말려 부서지는 파도. 작게 쓰면 물이 왕관처럼 튀는 모양이 된다.
// 메시: vertex.xy = 단면(바깥쪽, 높이), vertex.z = 단면을 따라간 위치(0 뒤쪽 ~ 1 말린 끝), uv.x = 각도
Shader "BalloonHero/Surge"
{
    Properties
    {
        _R ("Radius", Float) = 1
        _H ("Height", Float) = 1
        _W ("Width", Float) = 1
        _Fade ("Fade", Range(0, 1)) = 1
        _Seed ("Seed", Float) = 0
        _Spike ("Crown spikes", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-5" "IgnoreProjector" = "True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Studio.cginc"
            #include "World.cginc"
            float _R, _H, _W, _Fade, _Seed, _Spike;
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; float4 k : TEXCOORD2; };

            v2f vert(float4 vertex : POSITION, float3 normal : NORMAL, float2 uv : TEXCOORD0)
            {
                v2f o;
                float3 d = float3(cos(uv.x), 0, sin(uv.x));
                float t = _Time.y;
                float swell = vnoise(float3(d.xz * 2.6 + _Seed, t * 1.6)) + 0.5 * vnoise(float3(d.xz * 7.0 + _Seed, t * 2.6));
                float tooth = pow(saturate(0.5 + 0.5 * sin(uv.x * 13.0 + _Seed * 7.0 + 2.0 * swell)), 2.0);
                float h = vertex.y * _H * (1.0 + 0.34 * swell + _Spike * (tooth - 0.35));
                float x = vertex.x + vertex.y * 0.22 * swell;
                o.w = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz + d * max(_R + x * _W, 0.02) + float3(0, h, 0);
                o.n = normalize(d * normal.x * _H + float3(0, normal.y * _W, 0) + cross(d, float3(0, 1, 0)) * swell * 0.25);
                o.k = float4(vertex.z, vertex.y, uv.x, swell);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.w, 1));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float s = i.k.x, high = saturate(i.k.y), t = _Time.y;
                float3 v = normalize(i.w - _WorldSpaceCameraPos);
                // 물결이 벽을 타고 위로 빨려 올라간다
                float2 flow = float2(s * 5.0 - t * 3.2, t * 0.7);
                float3 ring = float3(cos(i.k.z), sin(i.k.z), 0) * _R;
                float a = vnoise(float3(ring.xy * 3.2, flow.x)), b = vnoise(float3(ring.xy * 8.5, flow.x * 2.2 + 9.0));
                float3 n = normalize(i.n + float3(a, 0.4 * b, b) * 0.38);
                if (dot(n, v) > 0.0) n = -n;

                float3 deep = float3(0.01, 0.20, 0.50), clear = float3(0.10, 0.72, 0.86);
                float light = 0.62 + 0.5 * saturate(dot(n, _SunDir));
                float3 day = saturate(_SunCol + _SkyCol * 0.9) * 0.9 + 0.12;
                float3 c = lerp(deep, clear, saturate(high * 0.85 + 0.25 * a)) * light * day;
                // 얇은 물마루로 햇빛이 비쳐 든다
                c += float3(0.10, 0.62, 0.55) * high * high * (0.35 + 0.45 * saturate(dot(v, _SunDir))) * day;
                float fres = pow(1.0 - saturate(-dot(v, n)), 4.0);
                float3 r = reflect(v, n);
                c = lerp(c, lerp(_FogCol, _SkyCol * 1.5, saturate(r.y)), 0.12 + 0.6 * fres);
                c += _SunCol * pow(saturate(dot(r, _SunDir)), 90.0) * 1.4;

                // 거품: 부서지는 끝, 벽의 줄무늬, 바닥에 끌리는 띠
                float lace = 0.5 + 0.5 * vnoise(float3(ring.xy * 5.0, flow.x * 1.3 + 4.0)), fine = 0.5 + 0.5 * vnoise(float3(ring.xy * 17.0, flow.x * 4.0));
                float foam = smoothstep(0.52, 0.80, s + 0.30 * (lace - 0.5) + 0.14 * (fine - 0.5));
                foam = max(foam, smoothstep(0.70, 0.84, lace * 0.7 + fine * 0.35) * 0.75 * smoothstep(0.12, 0.4, s));
                foam = max(foam, smoothstep(0.16, 0.05, s) * smoothstep(0.35, 0.6, lace) * 0.8);
                c = lerp(c, (0.82 + 0.18 * light) * lerp(float3(0.90, 0.97, 1.0), day, 0.35), saturate(foam));
                float alpha = lerp(0.86, 0.98, foam) * smoothstep(0.0, 0.14, s + 0.10 * (lace - 0.5)) * _Fade;
                // 앞쪽 밑동은 땅에 스며들듯 옅어진다
                alpha *= lerp(1.0, smoothstep(-0.02, 0.30, i.k.y), smoothstep(0.5, 0.75, s));
                // 카메라 바로 앞에서는 투명해져 화면을 가리지 않는다
                alpha *= lerp(0.10, 1.0, smoothstep(2.5, 7.5, distance(i.w, _WorldSpaceCameraPos)));
                // 사라질 때는 구멍이 숭숭 나며 흩어진다
                alpha *= smoothstep(0.0, 0.25, _Fade * 1.3 - (1.0 - lace) * 0.9 + 0.22);
                clip(alpha - 0.02);
                return float4(applyFog(c, i.w), saturate(alpha));
            }
            ENDCG
        }
    }
}
