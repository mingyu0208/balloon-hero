Shader "BalloonHero/Sky"
{
    Properties
    {
        _Top ("Top", Color) = (0.2, 0.5, 0.9, 1)
        _Hill ("Far hills", Color) = (0.3, 0.5, 0.5, 1)
        _Stars ("Stars", Range(0, 1)) = 0
        _Clouds ("Clouds", Range(0, 1)) = 0.6
        _Disc ("Sun or moon size", Float) = 0.05
        _Planet ("Planets", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Pass
        {
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Studio.cginc"
            #include "World.cginc"
            float4 _Top, _Hill;
            float _Stars, _Clouds, _Disc, _Planet;
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, vertex).xyz;
                o.d = w - _WorldSpaceCameraPos;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1));
                return o;
            }
            float3 ball(float3 c, float3 d, float3 at, float size, float3 color)
            {
                float3 z = normalize(at), x = normalize(cross(z, float3(0, 1, 0))), y = cross(x, z);
                float2 q = float2(dot(d, x), dot(d, y)) / size;
                float r = dot(q, q);
                if (r > 1.0 || dot(d, z) < 0.0) return c + color * 0.25 * exp(-max(sqrt(r) - 1.0, 0.0) * 4.0) * step(0.0, dot(d, z));
                float3 n = x * q.x + y * q.y - z * sqrt(1.0 - r);
                float band = 0.85 + 0.15 * sin(q.y * 9.0 + q.x * 2.0);
                return lerp(c, color * band, saturate(dot(n, normalize(_SunDir - z * 0.5)) + 0.25));
            }
            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.d);
                float up = saturate(d.y);
                float3 c = lerp(_FogCol, _Top.rgb, 1.0 - exp(-up * 3.6));
                float3 sp = d * 42.0, sc = floor(sp);
                float r = hash31(sc);
                c += step(0.965, r) * smoothstep(0.35, 0.0, length(frac(sp) - 0.5)) * _Stars * (0.6 + 0.4 * sin(_Time.y * 2.0 + r * 300.0)) * saturate(up * 5.0);
                float sd = dot(d, _SunDir);
                float ang = acos(clamp(sd, -1.0, 1.0));
                c += _SunCol * (0.30 * exp(-ang * 5.0) + 0.12 * exp(-ang * 1.6));
                c = lerp(c, saturate(_SunCol * 1.25 + 0.25), smoothstep(_Disc, _Disc * 0.86, ang));
                if (_Planet > 0.0)
                {
                    c = ball(c, d, float3(-0.7, 0.42, 0.6), 0.20, float3(0.95, 0.55, 0.75));
                    c = ball(c, d, float3(0.8, 0.30, 0.25), 0.09, float3(0.45, 0.85, 0.95));
                    c = ball(c, d, float3(0.1, 0.55, -0.8), 0.13, float3(0.65, 0.5, 1.0));
                }
                float2 cp = d.xz / (up + 0.18);
                float cl = vnoise(float3(cp * 1.1 + _Time.y * 0.012, 1.0)) + 0.5 * vnoise(float3(cp * 2.6 + _Time.y * 0.02, 6.0)) + 0.25 * vnoise(float3(cp * 5.5, 9.0));
                // 해 쪽으로 조금 옮긴 곳의 두께와 비교해 구름에 밝고 어두운 면을 만든다
                float2 to = _SunDir.xz * 0.22;
                float cl2 = vnoise(float3((cp + to) * 1.1 + _Time.y * 0.012, 1.0)) + 0.5 * vnoise(float3((cp + to) * 2.6 + _Time.y * 0.02, 6.0));
                float face = saturate(0.55 + (cl - cl2) * 0.9);
                float3 white = lerp(lerp(_FogCol, _Top.rgb, 0.35) * 0.92, saturate(_SunCol * 1.05 + _SkyCol * 0.55), face);
                float body = smoothstep(0.10, 0.52, cl);
                white += _SunCol * 0.35 * pow(saturate(sd), 8.0) * (1.0 - body);
                c = lerp(c, white, body * saturate(_Clouds * 1.25) * saturate(up * 6.0) * 0.92);
                float2 h = normalize(d.xz);
                float ridge = 0.055 + 0.045 * vnoise(float3(h * 3.0, 2.0)) + 0.018 * vnoise(float3(h * 11.0, 4.0));
                float ridge2 = 0.025 + 0.035 * vnoise(float3(h * 5.0, 12.0));
                c = lerp(c, lerp(_FogCol, _Hill.rgb, 0.35), smoothstep(ridge + 0.004, ridge, d.y));
                c = lerp(c, lerp(_FogCol, _Hill.rgb, 0.18), smoothstep(ridge2 + 0.004, ridge2, d.y));
                c = lerp(c, _FogCol, smoothstep(0.012, -0.004, d.y));
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
