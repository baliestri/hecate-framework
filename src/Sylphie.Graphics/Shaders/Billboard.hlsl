#ifdef AIR
#include "Air.hlsl"
#endif
#include "Focus.hlsl"
#include "Fog.hlsl"
#include "Region.hlsl"

cbuffer Camera : register(b0, space1) {
  row_major float4x4 ViewProjection;
  row_major float4x4 LightViewProjection;
  float4 Right; // xyz: right of the screen, in the world
  float4 Up; // xyz: top of the screen, in the world
  float4 FogColor; // a: density
  float4 FogPlane; // Meters from the start of the fog
  float4 FocusPlane; // Meters from the focus
  float4 FocusSettings; // For GetBlur
};

Texture2D<float4> Image : register(t0, space2);
SamplerState ImageSampler : register(s0, space2);

struct BillboardInput {
  float4 place : TEXCOORD0; // xyz: place of the pivot, w: rotation
  float4 shape : TEXCOORD1; // xy: size, zw: pivot, from the bottom left
  float4 source : TEXCOORD2; // xy: top left, zw: size
  float4 color : TEXCOORD3; // rgb: already lit and multiplied by the opacity, a: how much it covers
  uint corner : SV_VertexID;
};

struct BillboardOutput {
  float4 position : SV_Position;
  float2 uv : TEXCOORD0;
  nointerpolation float4 limits : TEXCOORD1; // xy: least uv of the part of the image, zw: greatest
  nointerpolation float4 color : TEXCOORD2;
};

struct FoggyOutput {
  BillboardOutput billboard;
  nointerpolation float4 fog : TEXCOORD3; // rgb: color, a: transmittance
#ifdef AIR
  nointerpolation float3 place : TEXCOORD5;
#endif
};

struct LayeredOutput {
  FoggyOutput foggy;
  nointerpolation float2 blur : TEXCOORD4;
};

BillboardOutput VSMain(BillboardInput input) {
  static const float2 CORNERS[6] = {float2(0, 0), float2(1, 0), float2(0, 1), float2(0, 1), float2(1, 0), float2(1, 1)};
  float2 corner = CORNERS[input.corner];
  float2 offset = (corner - input.shape.zw) * input.shape.xy;
  float sine, cosine;
  sincos(input.place.w, sine, cosine);
  offset = float2(offset.x * cosine - offset.y * sine, offset.x * sine + offset.y * cosine);
  float2 end = input.source.xy + input.source.zw;
  BillboardOutput output;
  output.position = mul(float4(input.place.xyz + Right.xyz * offset.x + Up.xyz * offset.y, 1), ViewProjection);
  output.uv = input.source.xy + input.source.zw * float2(corner.x, 1 - corner.y);
  output.limits = float4(min(input.source.xy, end), max(input.source.xy, end));
  output.color = input.color;
  return output;
}

float4 PSMain(BillboardOutput input) : SV_Target0 {
  // The linear colors of the image are already multiplied by its alpha.
  return ReadRegion(Image, ImageSampler, input.uv, input.limits) * input.color;
}

// The same with fog. Without it, the shaders above keep the particles as fast as they can be, and a value more between
// the two would make the GPU round a few pixels in another way from time to time.
FoggyOutput VSFoggy(BillboardInput input) {
  FoggyOutput output;
  output.billboard = VSMain(input);
  // It is parallel to the screen, so all of it is at the same distance.
  output.fog = float4(FogColor.rgb, GetTransmittance(input.place.xyz, FogColor, FogPlane));
#ifdef AIR
  output.place = input.place.xyz;
#endif
  return output;
}

float4 PSFoggy(FoggyOutput input) : SV_Target0 {
  float4 color = AddFog(PSMain(input.billboard), input.fog.rgb, input.fog.a);
#ifdef AIR
  color = AddAir(color, input.billboard.position.xy, input.place);
#endif
  return color;
}

// The same with how much it is blurred.
LayeredOutput VSLayered(BillboardInput input) {
  LayeredOutput output;
  output.foggy = VSFoggy(input);
  output.blur = GetBlur(input.place.xyz, FocusPlane, FocusSettings);
  return output;
}

LayeredColor PSLayered(LayeredOutput input) {
  return AddLayer(PSFoggy(input.foggy), input.blur);
}
