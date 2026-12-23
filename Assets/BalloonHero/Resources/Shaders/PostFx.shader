// 밝은 곳이 번지는 빛, 색감, 가장자리 어둡게
Shader "BalloonHero/PostFx"
{
    Properties { _MainTex ("", 2D) = "white" {}  _Bloom ("", 2D) = "black" {}  _Danger ("", Float) = 0  _Ice ("", Float) = 0 }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Bloom;
    float4 _MainTex_TexelSize;
    float _Danger, _Ice;
    float3 box(float2 uv, float s)
    {
        float4 o = _MainTex_TexelSize.xyxy * float4(-s, -s, s, s);
        return (tex2D(_MainTex, uv + o.xy).rgb + tex2D(_MainTex, uv + o.zy).rgb + tex2D(_MainTex, uv + o.xw).rgb + tex2D(_MainTex, uv + o.zw).rgb) * 0.25;
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag(v2f_img i) : SV_Target
            {
                float3 c = saturate(box(i.uv, 1.0));
                float b = max(c.r, max(c.g, c.b));
                return float4(c * smoothstep(0.78, 1.0, b), 1);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag(v2f_img i) : SV_Target { return float4(box(i.uv, 1.0), 1); }
            ENDCG
        }
        Pass
        {
            Blend One One
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag(v2f_img i) : SV_Target { return float4(box(i.uv, 0.5), 1); }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            v2f vert(appdata_img v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = o.uv2 = v.texcoord;
                #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0) o.uv2.y = 1 - o.uv2.y;
                #endif
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb;
                float3 b = tex2D(_Bloom, i.uv2).rgb * 0.22;
                c = 1.0 - (1.0 - saturate(c)) * (1.0 - saturate(b));
                float g = dot(c, float3(0.3, 0.59, 0.11));
                c = lerp(float3(g, g, g), c, 1.08);
                c = lerp(c, c * c * (3.0 - 2.0 * c), 0.22);
                float2 q = i.uv - 0.5;
                float edge = dot(q, q);
                c *= 1.0 - edge * 0.38;
                c = lerp(c, float3(0.75, 0.02, 0.08), saturate(edge * 1.5 - 0.12) * _Danger);
                c = lerp(c, float3(0.75, 0.92, 1.0), saturate(edge * 1.8 - 0.1) * _Ice);
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
