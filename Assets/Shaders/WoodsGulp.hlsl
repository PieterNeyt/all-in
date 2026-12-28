#ifndef ALLIN_WOODSGULP
#define ALLIN_WOODSGULP

// How the throat of the woods swallows. Set by WoodsThroat; the way out goes along z, the middle is at _WoodsRoom.x high.
float4x4 _WoodsIn, _WoodsOut; // from the world to the woods, and back
float4 _WoodsGulp;            // where the wave is along z, how tight it is, seconds since the last heartbeat, seconds
float4 _WoodsEye;             // whoever looks, in the woods
float4 _WoodsRoom;            // height of the middle

// 1 where a heartbeat is at this moment: it runs from deep inside to the lips.
float WoodsBeat(float along)
{
    float since = _WoodsGulp.z - (along + 22.0) * 0.022;
    return since < 0.0 ? 0.0 : exp(-7.0 * since);
}

// Every pass the same.
void WoodsGulp(inout float3 world, inout float3 normal)
{
    float3 p = mul(_WoodsIn, float4(world, 1.0)).xyz, n = mul((float3x3)_WoodsIn, normal);
    float2 q = p.xy - float2(0.0, _WoodsRoom.x), soft = float2(1.0, q.y < 0.0 ? 0.4 : 1.0);
    // It opens a little before it closes.
    float there = (p.z - _WoodsGulp.x) / 0.95, before = (p.z - _WoodsGulp.x - 1.5) / 0.8, tight = _WoodsGulp.y * exp(-there * there);
    float squeeze = tight - 0.22 * _WoodsGulp.y * exp(-before * before) + 0.016 * sin(_WoodsGulp.w * 1.4 - p.z * 0.6) + 0.008 * WoodsBeat(p.z);
    p.xy -= q * soft * squeeze;
    p.z += 0.45 * tight;
    n.z += dot(n.xy, q * soft) * tight * -2.0 * there / 0.95;
    // It bulges around a face, never through it.
    float3 away = p - _WoodsEye.xyz;
    float far = max(length(away), 1e-3);
    p = _WoodsEye.xyz + away / far * max(far, 0.3 + 0.4 * far);
    world = mul(_WoodsOut, float4(p, 1.0)).xyz;
    normal = normalize(mul((float3x3)_WoodsOut, n));
}
#endif
