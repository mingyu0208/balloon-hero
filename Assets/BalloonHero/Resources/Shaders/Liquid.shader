// 출렁이는 물방울 구슬과 보호막. _Body가 작으면 속이 비치는 비눗방울처럼 보인다.
Shader "BalloonHero/Liquid"
{
    Properties { _Body ("Body", Range(0, 1)) = 0.7  _Wobble ("Wobble", Float) = 0.1  _Color ("Color", Color) = (0.12, 0.62, 1, 1) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Studio.cginc"
            #include "World.cginc"
            float4 _Color;
            float _Body, _Wobble;
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; float3 d : TEXCOORD2; };
            float bump(float3 d, float s) { return 1.0 + _Wobble * (sin(d.y * 5.0 + _Time.y * 7.0 + s) * 0.5 + sin(d.x * 4.0 - _Time.y * 5.3 + s * 2.0) * 0.5 + sin(d.z * 6.0 + _Time.y * 6.1) * 0.35); }
            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                float3 at = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz, d = normalize(vertex.xyz);
                float3 a = normalize(cross(d, abs(d.y) > 0.9 ? float3(1, 0, 0) : float3(0, 1, 0))), b = cross(d, a);
                float3 p = d * bump(d, 0.0), pa = normalize(d + a * 0.05), pb = normalize(d + b * 0.05);
                float3 n = normalize(cross(pa * bump(pa, 0.0) - p, pb * bump(pb, 0.0) - p));
                if (dot(n, d) < 0.0) n = -n;
                o.w = mul(unity_ObjectToWorld, float4(p, 1)).xyz;
                o.n = mul((float3x3)unity_ObjectToWorld, n);
                o.d = d;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.w, 1));
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float3 v = normalize(i.w - _WorldSpaceCameraPos), n = normalize(i.n);
                float face = saturate(-dot(v, n)), fres = pow(1.0 - face, 2.6);
                float3 r = reflect(v, n), day = saturate(_SunCol + _SkyCol * 0.9) * 0.9 + 0.15;
                float3 sky = lerp(_GndCol * 0.8, lerp(_FogCol, _SkyCol * 1.6, saturate(r.y)), smoothstep(-0.15, 0.15, r.y));
                // 구슬 속 아래쪽에 맺히는 빛과 일렁이는 빛줄기
                float pool = pow(saturate(dot(n, -_SunDir) * 0.6 + 0.5), 3.0) * face;
                float caustic = smoothstep(0.16, 0.0, abs(vnoise(i.d * 3.4 + _Time.y * 0.9))) * face;
                float3 c = _Color.rgb * day * (0.50 + 0.55 * pool) + float3(0.5, 0.9, 1.0) * (caustic * 0.35 + pool * 0.35) * _Body;
                float3 film = 0.5 + 0.5 * cos(6.283 * (face * 1.6 + float3(0.0, 0.33, 0.67)) + i.d.y * 3.0 + _Time.y);
                c = lerp(c, lerp(sky, film, 0.35 * (1.0 - _Body)), saturate(fres * 0.85 + 0.08));
                float spark = pow(saturate(dot(r, _SunDir)), 120.0) * 1.6 + smoothstep(0.90, 0.95, dot(n, normalize(float3(-0.45, 0.75, 0.0) - v * 0.55))) * 0.7;
                c += spark;
                return float4(applyFog(c, i.w), saturate(lerp(0.07 + 0.75 * fres, 0.80 + 0.2 * fres, _Body) + spark));
            }
            ENDCG
        }
    }
}
