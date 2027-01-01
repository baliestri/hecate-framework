cbuffer Camera : register(b0, space1) {
  row_major float4x4 ViewProjection;
  row_major float4x4 LightViewProjection;
};

// The buffers come after the images, and the image of the mesh after the one of the air.
#ifdef AIR
#include "Air.hlsl"
#ifdef TEXTURE
#define IMAGE_REGISTER t3
#define IMAGE_SAMPLER_REGISTER s3
#define LIGHTS_REGISTER t4
#define CELLS_REGISTER t5
#else
#define LIGHTS_REGISTER t3
#define CELLS_REGISTER t4
#endif
#else
#ifdef TEXTURE
#define IMAGE_REGISTER t2
#define IMAGE_SAMPLER_REGISTER s2
#define LIGHTS_REGISTER t3
#define CELLS_REGISTER t4
#else
#define LIGHTS_REGISTER t2
#define CELLS_REGISTER t3
#endif
#endif
#include "Focus.hlsl"
#include "Fog.hlsl"
#include "Lighting.hlsl"
#include "Thin.hlsl"

#ifdef TEXTURE
#include "Texture.hlsl"

cbuffer Surface : register(b1, space1) {
  float Cutoff; // Least alpha of the image that appears
};

// The passes of the scene read the image after what lights it, and the ones with only the depth read nothing else.
Texture2D<float4> Image : register(IMAGE_REGISTER, space2);
SamplerState ImageSampler : register(IMAGE_SAMPLER_REGISTER, space2);
Texture2D<float4> Mask : register(t0, space2);
SamplerState MaskSampler : register(s0, space2);

// What the shaders of the pixels need for the image. A pixel at the edge of a triangle reads it at a place that the
// triangle covers. Its center can be outside, over another part of the image.
struct TexturePoint {
  centroid float2 uv : TEXCOORD5;
  nointerpolation float cutoff : TEXCOORD6;
};
#endif

struct VertexInput {
  float3 position : TEXCOORD0;
  float3 normal : TEXCOORD1;
  float4 color : TEXCOORD2; // a: emission
  float4 world0 : TEXCOORD3;
  float4 world1 : TEXCOORD4;
  float4 world2 : TEXCOORD5;
  float4 world3 : TEXCOORD6;
  float4 tint : TEXCOORD7; // a: opacity
#ifdef TEXTURE
  float2 uv : TEXCOORD8;
#endif
};

struct VertexOutput {
  float4 position : SV_Position;
  float3 world : TEXCOORD0;
  float3 normal : TEXCOORD1;
  float4 color : TEXCOORD2;
  float4 shadow : TEXCOORD3;
  nointerpolation float opacity : TEXCOORD4;
#ifdef TEXTURE
  TexturePoint surface;
#endif
};

struct ThinOutput {
  float4 position : SV_Position;
  nointerpolation float opacity : TEXCOORD0;
#ifdef TEXTURE
  TexturePoint surface;
#endif
};

#ifdef TEXTURE
TexturePoint GetTexturePoint(VertexInput input) {
  TexturePoint output;
  output.uv = input.uv;
  output.cutoff = Cutoff;
  return output;
}
#endif

VertexOutput VSMain(VertexInput input) {
  float4x4 model = float4x4(input.world0, input.world1, input.world2, input.world3);
  float3 squaredScale = float3(dot(input.world0.xyz, input.world0.xyz), dot(input.world1.xyz, input.world1.xyz),
                               dot(input.world2.xyz, input.world2.xyz));
  float4 world = mul(float4(input.position, 1), model);
  VertexOutput output;
  output.position = mul(world, ViewProjection);
  output.world = world.xyz;
  output.normal = mul(input.normal / squaredScale, (float3x3)model);
  output.color = float4(input.color.rgb * input.tint.rgb, input.color.a);
  output.shadow = mul(world, LightViewProjection);
  output.opacity = saturate(input.tint.a);
#ifdef TEXTURE
  output.surface = GetTexturePoint(input);
#endif
  return output;
}

float4 VSDepth(VertexInput input) : SV_Position {
  float4x4 model = float4x4(input.world0, input.world1, input.world2, input.world3);
  return mul(mul(float4(input.position, 1), model), ViewProjection);
}

void PSDepth() {
}

#ifdef TEXTURE
// The depth of the scene, without the holes.
void PSMaskedDepth(VertexOutput input) {
  ReadTexture(Image, ImageSampler, input.surface.uv, input.surface.cutoff);
}
#endif

ThinOutput VSThin(VertexInput input) {
  ThinOutput output;
  output.position = VSDepth(input);
  output.opacity = input.tint.a;
#ifdef TEXTURE
  output.surface = GetTexturePoint(input);
#endif
  return output;
}

void PSThinShadow(ThinOutput input) {
#ifdef TEXTURE
  ReadTexture(Mask, MaskSampler, input.surface.uv, input.surface.cutoff);
#endif
  ThinShadow(input.position.xy, input.opacity);
}

void PSThinOcclusion(ThinOutput input) {
#ifdef TEXTURE
  ReadTexture(Mask, MaskSampler, input.surface.uv, input.surface.cutoff);
#endif
  ThinOcclusion(input.position.xy, input.opacity);
}

float4 PSMain(VertexOutput input) : SV_Target0 {
  float3 surface = input.color.rgb;
#ifdef TEXTURE
  surface *= ReadTexture(Image, ImageSampler, input.surface.uv, input.surface.cutoff);
#endif
  float3 normal = normalize(input.normal);
  float occlusion = OcclusionMap.SampleLevel(OcclusionSampler, input.position.xy * Screen.xy, 0);
  float3 light = lerp(AmbientGround.rgb, AmbientSky.rgb, normal.y * 0.5 + 0.5) * occlusion;
  light += SunColor.rgb * saturate(dot(normal, SunDirection.xyz)) * SampleShadow(input.shadow, normal);
  light = AddLights(light, input.world, normal, true, occlusion);
  // The only place where the color is multiplied by the opacity.
  float4 color = float4(surface * (light + input.color.a), 1) * input.opacity;
  color = AddFog(color, FogColor.rgb, GetTransmittance(input.world, FogColor, FogPlane));
#ifdef AIR
  color = AddAir(color, input.position.xy, input.world);
#endif
  return color;
}

// The same with how much it is blurred.
FocusedColor PSFocused(VertexOutput input) {
  return AddBlur(PSMain(input), GetBlur(input.world, FocusPlane, FocusSettings));
}

LayeredColor PSLayered(VertexOutput input) {
  return AddLayer(PSMain(input), GetBlur(input.world, FocusPlane, FocusSettings));
}
