// 바닥에 깔린 물방울. 수백 개를 한 번에 그린다.
Shader "BalloonHero/Gem"
{
    Properties { _Color ("Color", Color) = (0.2, 0.75, 1, 1) }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "World.cginc"
            float4 _Color;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 at = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
                o.w = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.w.y += sin(_Time.y * 3.0 + at.x * 2.0 + at.z) * 0.06;
                o.n = UnityObjectToWorldNormal(v.normal);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.w, 1));
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float3 v = normalize(i.w - _WorldSpaceCameraPos), n = normalize(i.n);
                if (dot(n, v) > 0.0) n = -n;
                float3 s = toStudio(n);
                float face = saturate(-dot(v, n));
                float3 c = _Color.rgb * (0.55 + 0.45 * s.y + 0.35 * face);
                c += _Color.rgb * pow(1.0 - face, 2.0) * 0.9;
                c += smoothstep(0.90, 0.95, dot(s, normalize(float3(-0.45, 0.55, -0.7))));
                c += smoothstep(0.965, 0.985, dot(s, normalize(float3(0.45, -0.5, -0.74)))) * 0.5;
                return float4(applyFog(c, i.w), 1);
            }
            ENDCG
        }
    }
}
