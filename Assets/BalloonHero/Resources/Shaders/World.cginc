// 햇빛, 하늘빛, 안개. 값은 단계마다 World.cs가 전역으로 넣는다.
#ifndef BALLOON_WORLD_INCLUDED
#define BALLOON_WORLD_INCLUDED

float3 _SunDir, _SunCol, _SkyCol, _GndCol, _FogCol;
float4 _FogRange;   // x: 시작 거리, y: 끝 거리

float3 applyFog(float3 c, float3 w)
{
    float3 d = w - _WorldSpaceCameraPos;
    float f = smoothstep(_FogRange.x, _FogRange.y, length(d.xz));
    // 해가 있는 쪽 안개는 햇빛에 물든다
    float glow = pow(saturate(dot(normalize(d), _SunDir)), 6.0);
    return lerp(c, _FogCol + _SunCol * glow * 0.16, f);
}

float3 litColor(float3 albedo, float3 n, float3 v, float shadow, float gloss)
{
    float nl = dot(n, _SunDir);
    // 경계가 부드러운 장난감 같은 명암
    float d = smoothstep(-0.15, 0.65, nl) * lerp(0.12, 1.0, shadow);
    float3 amb = lerp(_GndCol, _SkyCol, n.y * 0.5 + 0.5);
    float3 c = albedo * (amb + _SunCol * d);
    float rim = pow(1.0 - saturate(-dot(v, n)), 3.0) * saturate(n.y * 0.6 + 0.6);
    c += _SkyCol * rim * (0.12 + 0.5 * gloss);
    float3 h = normalize(_SunDir - v);
    c += _SunCol * pow(saturate(dot(n, h)), 48.0) * gloss * shadow;
    return c;
}

// studio()는 카메라가 +z를 본다고 가정하므로 카메라 기준 방향으로 바꿔서 쓴다
float3 toStudio(float3 d) { return float3(dot(UNITY_MATRIX_V[0].xyz, d), dot(UNITY_MATRIX_V[1].xyz, d), -dot(UNITY_MATRIX_V[2].xyz, d)); }
#endif
