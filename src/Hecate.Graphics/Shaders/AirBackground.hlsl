#include "Air.hlsl"

// Covers what has nothing in front of it, at the farthest depth.
float4 VSMain(uint id : SV_VertexID) : SV_Position {
  return float4(float2((id << 1) & 2, id & 2) * float2(2, -2) + float2(-1, 1), 1, 1);
}

// The color that is already there is multiplied by the alpha.
float4 PSMain(float4 position : SV_Position) : SV_Target0 {
  return ReadAir(position.xy, Place.slope.w);
}
