// What lights the scene. Before including it, define LIGHTS_REGISTER and CELLS_REGISTER, because buffers come after the
// images of a shader, and not all of them have the same number of images.

cbuffer Lighting : register(b0, space3) {
  float4 SunDirection; // xyz: from surface to sun, w: side of a texel of the shadow map, as a depth of it
  float4 SunColor;
  float4 AmbientSky;
  float4 AmbientGround;
  float4 Screen; // xy: 1 / size, z: rows of the grid, w: 1 / shadow map size
  float4 Grid; // xy: X and Z of the first cell of the lights, z: 1 / side of a cell, w: columns
  float4 FogColor; // a: density
  float4 FogPlane; // Meters from the start of the fog
  float4 FocusPlane; // Meters from the focus
  float4 FocusSettings; // For GetBlur
};

Texture2D<float> ShadowMap : register(t0, space2);
SamplerComparisonState ShadowSampler : register(s0, space2);
Texture2D<float> OcclusionMap : register(t1, space2);
SamplerState OcclusionSampler : register(s1, space2);
ByteAddressBuffer Lights : register(LIGHTS_REGISTER, space2); // For each light, its position and radius, and then its color.
ByteAddressBuffer Cells : register(CELLS_REGISTER, space2); // Where the list of each cell starts and ends, and then the lists.

float SampleShadow(float4 position, float3 normal) {
  float2 uv = position.xy * float2(0.5, -0.5) + 0.5;
  // In texels, because a larger one covers more of a slope.
  float bias = lerp(11.4, 2, saturate(dot(normal, SunDirection.xyz))) * SunDirection.w;
  float light = 0;
  for (int y = -2; y <= 2; y++) {
    for (int x = -2; x <= 2; x++) {
      light += ShadowMap.SampleCmpLevelZero(ShadowSampler, uv + float2(x, y) * Screen.w, position.z - bias);
    }
  }
  return light / 25;
}

// Where the list of lights of the cell under a point starts and ends.
uint2 FindLights(float3 world) {
  float2 cell = floor((world.xz - Grid.xy) * Grid.z);
  if (any(cell < 0) || cell.x >= Grid.w || cell.y >= Screen.z) { return 0; }

  return Cells.Load2(((uint)cell.y * (uint)Grid.w + (uint)cell.x) * 4);
}

// Adds the point lights that reach a point. A surface without a direction takes them whole from any side.
float3 AddLights(float3 light, float3 world, float3 normal, bool hasDirection, float occlusion) {
  uint2 range = FindLights(world);
  for (uint index = range.x; index < range.y; index++) {
    uint address = Cells.Load(index * 4) * 32;
    float4 position = asfloat(Lights.Load4(address)); // w: radius
    float3 color = asfloat(Lights.Load3(address + 16));
    float3 offset = position.xyz - world;
    float distance = length(offset);
    float falloff = saturate(1 - pow(distance / position.w, 4));
    float attenuation = falloff * falloff / (1 + distance * distance);
    float facing = hasDirection ? saturate(dot(normal, offset / max(distance, 0.001))) : 1;
    light += color * facing * attenuation * occlusion;
  }
  return light;
}
