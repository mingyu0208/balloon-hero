Shader "BalloonHero/Water"
{
    Properties
    {
        _Color ("Tint", Color) = (0.6, 0.85, 1, 1)
        _Pole ("Hit direction (object)", Vector) = (0, 0, -1, 0)
        _T ("Burst time 0..1", Float) = 0
        _Seed ("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Studio.cginc"
            #include "World.cginc"

            float4 _Color, _Pole;
            float _T, _Seed;

            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; float3 d : TEXCOORD2; };

            v2f vert(float4 vertex : POSITION, float3 normal : NORMAL)
            {
                v2f o;
                float3 pole = normalize(_Pole.xyz);
                float3 p = burstWater(vertex.xyz, pole, _T, _Seed);
                float3 a = normalize(cross(normal, abs(normal.y) > 0.9 ? float3(1, 0, 0) : float3(0, 1, 0)));
                float3 b = cross(normal, a);
                float e = 0.03;
                float3 n = cross(burstWater(vertex.xyz + a * e, pole, _T, _Seed) - p,
                                 burstWater(vertex.xyz + b * e, pole, _T, _Seed) - p);
                n = normalize(n + normal * 1e-5);
                if (dot(n, p) < 0.0) n = -n;
                o.w = mul(unity_ObjectToWorld, float4(p, 1)).xyz;
                o.n = mul((float3x3)unity_ObjectToWorld, n);
                o.d = normalize(vertex.xyz);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.w, 1));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                // 구멍이 뚫리며 물줄기로 갈라진다
                float hole = vnoise(i.d * 3.1 + _Seed) * 0.6 + vnoise(i.d * 7.3 + _Seed * 2.0) * 0.4;
                float cut = smoothstep(0.38, 1.0, _T) * 1.7 - 0.78;
                clip(hole - cut);
                float rim = smoothstep(0.10, 0.0, hole - cut) * step(0.38, _T);

                float3 v = toStudio(normalize(i.w - _WorldSpaceCameraPos));
                float3 n = toStudio(normalize(i.n));
                float amp = 0.10 + 0.35 * _T;
                n = normalize(n + amp * float3(vnoise(i.d * 8.0 + _T * 4.0), vnoise(i.d * 8.0 + 17.0 + _T * 4.0), vnoise(i.d * 8.0 + 43.0)));
                if (dot(n, v) > 0.0) n = -n;
                float3 c = tint(throughWater(v, n), _Color.rgb) * 1.15 + studio(reflect(v, n)) * (schlick(v, n) + 0.12);
                c += _Color.rgb * _Color.rgb * 0.14 + rim * 0.55;
                c = filmic(c * 1.15);
                return float4(applyFog(c, i.w), 1);
            }
            ENDCG
        }
    }
}
