// Fills the grid of the air. Each column goes away from the camera, and each slice of it has the light of all the air
// before its end, and how much of what is behind is still seen.

#include "AirSpan.hlsl"
#include "Attenuation.hlsl"

cbuffer AirLight : register(b0, space2) {
  AirPlace Place;
  float4 Start; // xyz: what is seen at the corner of the grid, at the camera, w: columns
  float4 StartAcross; // xyz: how much it changes across the grid, w: rows
  float4 StartUp; // xyz: how much it changes up the grid
  float4 Step; // The same for each meter away from the camera
  float4 StepAcross;
  float4 StepUp;
  float4 Color; // rgb: how much of the light it gives back, a: density at the bottom
  float4 Ambient;
  float4 SunColor;
  float4 LightGrid; // xy: X and Z of the first cell of the lights, z: 1 / side of a cell, w: columns
  float4 LightRows; // x: rows of the cells
  float4 FogColor; // a: density
  float4 FogPlane; // Meters from the start of the fog
  row_major float4x4 LightViewProjection;
};

#ifdef PATCHES
struct AirPatch {
  float4 place; // xyz: center, w: density there
  float4 scale; // 1 / radius
  float4 color;
};

cbuffer AirPatches : register(b1, space2) {
  float4 Base; // x: top, y: bottom, z: density at the bottom, w: number of patches
  AirPatch Patches[8]; // RenderFrame.cs has the same number.
};

// Returns how much of each light a part of the air gives back, and its density in the alpha.
float4 FindAirAt(float3 world) {
  float density = Base.z * saturate((Base.x - world.y) / (Base.x - Base.y));
  float3 given = Color.rgb * density;
  for (uint index = 0; index < (uint)Base.w; index++) {
    float3 offset = (world - Patches[index].place.xyz) * Patches[index].scale.xyz;
    // It gets to nothing without a corner, so the edge is not seen.
    float amount = saturate(1 - dot(offset, offset));
    amount *= amount * Patches[index].place.w;
    density += amount;
    given += Patches[index].color.rgb * amount;
  }
  return float4(given / max(density, 0.000001), density);
}
#endif

Texture2D<float> ShadowMap : register(t0, space0);
SamplerComparisonState ShadowSampler : register(s0, space0);
ByteAddressBuffer Lights : register(t1, space0); // The same as in Lighting.hlsl.
ByteAddressBuffer Cells : register(t2, space0);
RWTexture3D<float4> Result : register(u0, space1);

float3 FindPoint(float2 place, float depth) {
  float3 start = Start.xyz + StartAcross.xyz * place.x + StartUp.xyz * place.y;
  return start + (Step.xyz + StepAcross.xyz * place.x + StepUp.xyz * place.y) * depth;
}

// Where the shadows are read in each part of the air, from its center. They are always the same, so nothing shimmers.
static const float3 POINTS[4] = {float3(-0.375, 0.125, -0.375), float3(-0.125, -0.375, 0.125),
                                 float3(0.125, 0.375, -0.125), float3(0.375, -0.125, 0.375)};

float2 FindPlace(float2 place, uint index) {
  return place + POINTS[index].xy / float2(Start.w, StartAcross.w);
}

// Returns how much of the sun reaches a part of the air. Each point has its own way through the air, or the ones below
// the center would be under the ground.
float SampleSun(float2 place, float2 spans[4], uint slice) {
  float light = 0;
  for (uint index = 0; index < 4; index++) {
    float depth = lerp(spans[index].x, spans[index].y, (slice + 0.5 + POINTS[index].z) / AIR_SLICES);
    float3 world = FindPoint(FindPlace(place, index), depth);
    float3 seen = mul(float4(world, 1), LightViewProjection).xyz;
    // The map has all that can be between the sun and what is on the screen.
    bool isOutside = any(abs(seen.xy) > 1) || seen.z > 1;
    light += isOutside ? 1
                       : ShadowMap.SampleCmpLevelZero(ShadowSampler, seen.xy * float2(0.5, -0.5) + 0.5, seen.z);
  }
  return light / 4;
}

float3 SampleLights(float3 world) {
  float2 cell = floor((world.xz - LightGrid.xy) * LightGrid.z);
  if (any(cell < 0) || cell.x >= LightGrid.w || cell.y >= LightRows.x) { return 0; }

  uint2 range = Cells.Load2(((uint)cell.y * (uint)LightGrid.w + (uint)cell.x) * 4);
  float3 light = 0;
  for (uint index = range.x; index < range.y; index++) {
    uint address = Cells.Load(index * 4) * 32;
    float4 position = asfloat(Lights.Load4(address)); // w: radius
    float3 offset = position.xyz - world;
    float squared = dot(offset, offset);
    // The cells do not know the height.
    if (squared < position.w * position.w) {
      light += asfloat(Lights.Load3(address + 16)) * GetAttenuation(sqrt(squared), position.w);
    }
  }
  return light;
}

[numthreads(8, 8, 1)]
void CSMain(uint3 id : SV_DispatchThreadID) {
  if (id.x >= (uint)Start.w || id.y >= (uint)StartAcross.w) { return; }

  float2 place = (id.xy + 0.5) / float2(Start.w, StartAcross.w);
  float2 span = FindAir(Place, place);
  float thickness = (span.y - span.x) / AIR_SLICES;
  float meters = thickness * length(Step.xyz + StepAcross.xyz * place.x + StepUp.xyz * place.y);
  float2 spans[4];
  for (uint index = 0; index < 4; index++) {
    spans[index] = FindAir(Place, FindPlace(place, index));
  }

  float3 light = 0;
  float transmittance = 1;
  Result[uint3(id.xy, 0)] = float4(light, transmittance);
  for (uint slice = 0; slice < AIR_SLICES; slice++) {
    if (thickness > 0) {
      float depth = span.x + (slice + 0.5) * thickness;
      float3 world = FindPoint(place, depth);
      // The density changes in a line, so the one of the middle is the one of the whole slice.
#ifdef PATCHES
      float4 air = FindAirAt(world);
      float density = air.a;
#else
      float density = Color.a * saturate((Place.layer.x - world.y) / (Place.layer.x - Place.layer.y));
#endif
      float passed = exp(-density * meters);
      float fog = exp(-FogColor.a * max(dot(float4(world, 1), FogPlane), 0));
      float3 received = Ambient.rgb + SunColor.rgb * SampleSun(place, spans, slice) + SampleLights(world);
#ifdef PATCHES
      light += air.rgb * received * (transmittance * (1 - passed) * fog);
#else
      light += Color.rgb * received * (transmittance * (1 - passed) * fog);
#endif
      transmittance *= passed;
    }
    Result[uint3(id.xy, slice + 1)] = float4(light, transmittance);
  }
}
