// Reads the air between the camera and a point of the scene. It has the same place in every
// shader, after the images that light the scene.

#include "AirSpan.hlsl"

cbuffer Air : register(b1, space3) {
  AirPlace Place;
};

Texture3D<float4> AirMap : register(t2, space2);
SamplerState AirSampler : register(s2, space2);

// Returns the light of the air in front of what a pixel shows, and how much of it is still seen.
// pixel: center of the pixel in the scene
// depth: meters from the camera, in the direction that it looks
float4 ReadAir(float2 pixel, float depth) {
  float2 place = pixel * Place.pixels.xy + Place.pixels.zw;
  float2 span = FindAir(Place, place);
  float progress = saturate((depth - span.x) / max(span.y - span.x, 0.0001));
  // From the center of the first slice, which has no air before it, to the center of the last one.
  return AirMap.SampleLevel(AirSampler, float3(place, (progress * AIR_SLICES + 0.5) / (AIR_SLICES + 1)), 0);
}

// Puts the air in front of a color that is already multiplied by its opacity. What only adds up gets weaker, without
// bringing the light of the air again.
float4 AddAir(float4 color, float2 pixel, float3 world) {
  float4 air = ReadAir(pixel, dot(float4(world, 1), Place.plane));
  return float4(color.rgb * air.a + air.rgb * color.a, color.a);
}
