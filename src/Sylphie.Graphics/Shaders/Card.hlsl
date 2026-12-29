#include "Region.hlsl"

cbuffer Camera : register(b0, space1) {
  row_major float4x4 ViewProjection;
  row_major float4x4 LightViewProjection;
};

Texture2D<float4> Image : register(t0, space2);
SamplerState ImageSampler : register(s0, space2);

struct CardInput {
  float4 corner : TEXCOORD0; // w: least alpha that appears, or 0 without a mask
  float4 right : TEXCOORD1; // w: opacity
  float4 up : TEXCOORD2; // w: not used
  float4 source : TEXCOORD3; // xy: top left, zw: size
  float4 color : TEXCOORD4; // a: how much it covers
  uint vertex : SV_VertexID;
};

struct CardOutput {
  float4 position : SV_Position;
  float2 uv : TEXCOORD0;
  nointerpolation float4 limits : TEXCOORD1; // xy: least uv of the part of the image, zw: greatest
  nointerpolation float4 color : TEXCOORD2;
  nointerpolation float2 settings : TEXCOORD3; // x: least alpha, y: opacity
};

float2 GetCorner(uint index) {
  static const float2 CORNERS[6] = {float2(0, 0), float2(1, 0), float2(0, 1), float2(0, 1), float2(1, 0), float2(1, 1)};
  return CORNERS[index];
}

float2 GetUv(float4 source, float2 corner) {
  return source.xy + source.zw * float2(corner.x, 1 - corner.y);
}

float4 GetLimits(float4 source) {
  float2 end = source.xy + source.zw;
  return float4(min(source.xy, end), max(source.xy, end));
}

CardOutput VSMain(CardInput input) {
  float2 corner = GetCorner(input.vertex);
  float3 world = input.corner.xyz + input.right.xyz * corner.x + input.up.xyz * corner.y;
  CardOutput output;
  output.position = mul(float4(world, 1), ViewProjection);
  output.uv = GetUv(input.source, corner);
  output.limits = GetLimits(input.source);
  output.color = input.color;
  output.settings = float2(input.corner.w, input.right.w);
  return output;
}

float4 PSMain(CardOutput input) : SV_Target0 {
  // The linear colors of the image are already multiplied by its alpha.
  float4 image = ReadRegion(Image, ImageSampler, input.uv, input.limits);
  if (input.settings.x > 0) {
    // Only the alpha of the image counts, so the shape does not change with the opacity. What appears is whole.
    clip(image.a - input.settings.x);
    image = float4(image.rgb / image.a, 1);
  }
  // The only place where the color is multiplied by the opacity.
  return image * input.color * input.settings.y;
}
