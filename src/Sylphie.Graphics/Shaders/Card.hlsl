cbuffer Camera : register(b0, space1) {
  row_major float4x4 ViewProjection;
  row_major float4x4 LightViewProjection;
};

#ifdef AIR
#define IMAGE_REGISTER t3
#define IMAGE_SAMPLER_REGISTER s3
#define LIGHTS_REGISTER t4
#define CELLS_REGISTER t5
#include "Air.hlsl"
#else
#define IMAGE_REGISTER t2
#define IMAGE_SAMPLER_REGISTER s2
#define LIGHTS_REGISTER t3
#define CELLS_REGISTER t4
#endif
#include "Focus.hlsl"
#include "Fog.hlsl"
#include "Lighting.hlsl"
#include "Region.hlsl"
#include "Thin.hlsl"

// The color reads the image after what lights it, and the depth reads nothing else.
Texture2D<float4> Image : register(IMAGE_REGISTER, space2);
SamplerState ImageSampler : register(IMAGE_SAMPLER_REGISTER, space2);
Texture2D<float4> Mask : register(t0, space2);
SamplerState MaskSampler : register(s0, space2);

// The numbers of CardLight.
static const uint NO_LIGHT = 0;
static const uint TURNING = 1;

struct CardInput {
  float4 corner : TEXCOORD0; // w: least alpha that appears, or 0 without a mask
  float4 right : TEXCOORD1; // w: opacity
  float4 up : TEXCOORD2; // w: emission
  float4 shadowCorner : TEXCOORD3; // w: what lights it
  float4 shadowRight : TEXCOORD4; // w: whether it casts a shadow
  float4 shadowUp : TEXCOORD5; // w: how far toward the sun its shadow is read
  float4 source : TEXCOORD6; // xy: top left, zw: size
  float4 color : TEXCOORD7; // a: how much it covers
  uint vertex : SV_VertexID;
};

struct CardOutput {
  float4 position : SV_Position;
  float3 world : TEXCOORD0;
  float4 shadow : TEXCOORD1;
  float2 uv : TEXCOORD2;
  nointerpolation float4 limits : TEXCOORD3; // xy: least uv of the part of the image, zw: greatest
  nointerpolation float4 color : TEXCOORD4;
  nointerpolation float3 normal : TEXCOORD5;
  nointerpolation float3 settings : TEXCOORD6; // x: least alpha, y: opacity, z: emission
  nointerpolation uint light : TEXCOORD7;
};

struct MaskOutput {
  float4 position : SV_Position;
  float2 uv : TEXCOORD0;
  nointerpolation float4 limits : TEXCOORD1;
  nointerpolation float2 settings : TEXCOORD2; // x: least alpha, y: opacity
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
  // What turns with the camera crosses the rectangle of its shadow. Each point takes the light of its place there, a
  // little closer to the sun, so that it does not find its own shadow.
  float3 lit = input.shadowCorner.xyz + input.shadowRight.xyz * corner.x + input.shadowUp.xyz * corner.y;
  float3 shadowNormal = normalize(cross(input.shadowRight.xyz, input.shadowUp.xyz));
  lit += shadowNormal * input.shadowUp.w;
  CardOutput output;
  output.position = mul(float4(world, 1), ViewProjection);
  output.world = world;
  output.shadow = mul(float4(lit, 1), LightViewProjection);
  output.uv = GetUv(input.source, corner);
  output.limits = GetLimits(input.source);
  output.color = input.color;
  output.normal = shadowNormal;
  output.settings = float3(input.corner.w, input.right.w, input.up.w);
  output.light = (uint)input.shadowCorner.w;
  return output;
}

float3 GetLight(CardOutput input, bool isFront) {
  if (input.light == NO_LIGHT) { return 1; }

  // Only what has a mask is in the depth that the occlusion comes from.
  float occlusion = input.settings.x > 0 ? OcclusionMap.SampleLevel(OcclusionSampler, input.position.xy * Screen.xy, 0)
                                         : 1;
  if (input.light == TURNING) {
    // Its own direction would make it lighter in one view than in another, so the sun reaches it as it does the ground.
    float3 light = (AmbientSky.rgb + AmbientGround.rgb) / 2 * occlusion;
    light += SunColor.rgb * saturate(SunDirection.y) * SampleShadow(input.shadow, input.normal);
    return AddLights(light, input.world, 0, false, occlusion);
  }

  float3 normal = isFront ? input.normal : -input.normal;
  float3 light = lerp(AmbientGround.rgb, AmbientSky.rgb, normal.y * 0.5 + 0.5) * occlusion;
  light += SunColor.rgb * saturate(dot(normal, SunDirection.xyz)) * SampleShadow(input.shadow, normal);
  return AddLights(light, input.world, normal, true, occlusion);
}

float4 PSMain(CardOutput input, bool isFront : SV_IsFrontFace) : SV_Target0 {
  // The linear colors of the image are already multiplied by its alpha.
  float4 image = ReadRegion(Image, ImageSampler, input.uv, input.limits);
  if (input.settings.x > 0) {
    // Only the alpha of the image counts, so the shape does not change with the opacity. What appears is whole.
    clip(image.a - input.settings.x);
    image = float4(image.rgb / image.a, 1);
  }
  // The only place where the color is multiplied by the opacity.
  float4 color = image * float4(input.color.rgb * (GetLight(input, isFront) + input.settings.z), input.color.a) *
                 input.settings.y;
  color = AddFog(color, FogColor.rgb, GetTransmittance(input.world, FogColor, FogPlane));
#ifdef AIR
  color = AddAir(color, input.position.xy, input.world);
#endif
  return color;
}

// The same with how much it is blurred.
FocusedColor PSFocused(CardOutput input, bool isFront : SV_IsFrontFace) {
  return AddBlur(PSMain(input, isFront), GetBlur(input.world, FocusPlane, FocusSettings));
}

LayeredColor PSLayered(CardOutput input, bool isFront : SV_IsFrontFace) {
  return AddLayer(PSMain(input, isFront), GetBlur(input.world, FocusPlane, FocusSettings));
}

// Seen by the camera, for what the occlusion reads. Without a mask, it takes no place.
MaskOutput VSOcclusion(CardInput input) {
  float2 corner = GetCorner(input.vertex);
  float3 world = input.corner.xyz + input.right.xyz * corner.x + input.up.xyz * corner.y;
  MaskOutput output;
  output.position = input.corner.w > 0 ? mul(float4(world, 1), ViewProjection) : 0;
  output.uv = GetUv(input.source, corner);
  output.limits = GetLimits(input.source);
  output.settings = float2(input.corner.w, input.right.w);
  return output;
}

// Seen by the sun. Without a shadow, it takes no place.
MaskOutput VSShadow(CardInput input) {
  float2 corner = GetCorner(input.vertex);
  float3 world = input.shadowCorner.xyz + input.shadowRight.xyz * corner.x + input.shadowUp.xyz * corner.y;
  MaskOutput output;
  output.position = input.shadowRight.w > 0 ? mul(float4(world, 1), ViewProjection) : 0;
  output.uv = GetUv(input.source, corner);
  output.limits = GetLimits(input.source);
  output.settings = float2(input.corner.w, input.right.w);
  return output;
}

void PSShadow(MaskOutput input) {
  clip(ReadRegion(Mask, MaskSampler, input.uv, input.limits).a - input.settings.x);
  ThinShadow(input.position.xy, input.settings.y);
}

void PSOcclusion(MaskOutput input) {
  clip(ReadRegion(Mask, MaskSampler, input.uv, input.limits).a - input.settings.x);
  ThinOcclusion(input.position.xy, input.settings.y);
}
