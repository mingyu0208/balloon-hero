// 휘돌며 올라가는 물기둥(용오름, 간헐천). 메시: vertex.x = 각도, vertex.y = 높이(0~1)
Shader "BalloonHero/Twister"
{
    Properties
    {
        _R0 ("Bottom radius", Float) = 0.3
        _R1 ("Top radius", Float) = 1
        _H ("Height", Float) = 4
        _Flare ("Flare power", Float) = 1.6
        _Twist ("Twist", Float) = 4
        _Spin ("Spin", Float) = 5
        _Rise ("Rise", Float) = 1
        _Sway ("Sway", Float) = 0.3
        _Fade ("Fade", Range(0, 1)) = 1
        _Seed ("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-4" "IgnoreProjector" = "True" }
        CGINCLUDE
        #pragma target 3.0
        #include "UnityCG.cginc"
        #include "Studio.cginc"
        #include "World.cginc"
        float _R0, _R1, _H, _Flare, _Twist, _Spin, _Rise, _Sway, _Fade, _Seed;
        struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; float2 k : TEXCOORD2; };

        v2f vert(float4 vertex : POSITION)
        {
            v2f o;
            float a = vertex.x, k = vertex.y, t = _Time.y;
            float3 d = float3(cos(a), 0, sin(a));
            float turn = a + k * _Twist - t * _Spin;
            float swell = 0.10 * sin(turn * 3.0 + _Seed) + 0.07 * sin(turn * 5.0 - k * 9.0 + _Seed);
            float r = (_R0 + (_R1 - _R0) * pow(k, _Flare)) * (1.0 + swell) + _R0 * 0.9 * pow(1.0 - k, 8.0);
            float3 c = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
            c.xz += _Sway * k * float2(sin(t * 3.1 + k * 3.5 + _Seed), cos(t * 2.7 + k * 3.0 + _Seed));
            o.w = c + d * r + float3(0, k * _H, 0);
            float slope = (_R1 - _R0) * _Flare * pow(max(k, 0.001), _Flare - 1.0) / max(_H, 0.01);
            o.n = normalize(d - float3(0, slope, 0) + cross(d, float3(0, 1, 0)) * cos(turn * 3.0 + _Seed) * 0.30);
            o.k = float2(a, k);
            o.pos = mul(UNITY_MATRIX_VP, float4(o.w, 1));
            return o;
        }

        float4 frag(v2f i) : SV_Target
        {
            float k = i.k.y, t = _Time.y, turn = i.k.x + k * _Twist - t * _Spin;
            float2 ring = float2(cos(turn), sin(turn));
            float up = k * _H * 0.55 - t * _Rise;
            // 감아 도는 물살: 비스듬히 길게 늘어난 무늬
            float a = vnoise(float3(ring * 2.2, up + _Seed)), b = vnoise(float3(ring * 5.5, up * 1.9 + 7.0)), e = vnoise(float3(ring * 13.0, up * 3.2 + 3.0));
            float3 v = normalize(i.w - _WorldSpaceCameraPos), n = normalize(i.n + float3(a, 0.5 * b, b) * 0.35);
            if (dot(n, v) > 0.0) n = -n;
            float3 day = saturate(_SunCol + _SkyCol * 0.9) * 0.9 + 0.12;
            float light = 0.66 + 0.45 * saturate(dot(n, _SunDir));
            float3 c = lerp(float3(0.02, 0.27, 0.60), float3(0.14, 0.74, 0.90), saturate(0.45 + 0.55 * a + 0.35 * k)) * light * day;
            float fres = pow(1.0 - saturate(-dot(v, n)), 3.0);
            c = lerp(c, _SkyCol * 1.4, 0.10 + 0.40 * fres);
            c += _SunCol * pow(saturate(dot(reflect(v, n), _SunDir)), 60.0) * 1.1;
            float foam = smoothstep(0.18, 0.55, a * 0.45 + b * 0.55 + e * 0.30);
            foam = max(foam, smoothstep(0.16, 0.0, k + 0.05 * b) * 0.9);
            foam = max(foam, smoothstep(0.80, 1.0, k + 0.12 * b));
            c = lerp(c, (0.85 + 0.15 * light) * lerp(float3(0.92, 0.98, 1.0), day, 0.3), foam * 0.88);
            float alpha = saturate(0.42 + 0.35 * fres + 0.50 * foam);
            // 위는 물보라로 흩어지고 아래는 바닥에 스민다
            alpha *= smoothstep(1.0, 0.72, k + 0.16 * b) * smoothstep(0.0, 0.05, k) * _Fade;
            alpha *= lerp(0.10, 1.0, smoothstep(2.5, 7.5, distance(i.w, _WorldSpaceCameraPos)));
            return float4(applyFog(c, i.w), alpha);
        }
        ENDCG
        // 뒷벽을 먼저 그려 속이 비쳐 보이게 한다
        Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Front CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDCG }
        Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Back CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDCG }
    }
}
