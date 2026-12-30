cbuffer Camera : register(b0, space1) {
  row_major float4x4 ViewProjection;
  row_major float4x4 LightViewProjection;
};

#ifdef AIR
#define LIGHTS_REGISTER t3
#define CELLS_REGISTER t4
#include "Air.hlsl"
#else
#define LIGHTS_REGISTER t2
#define CELLS_REGISTER t3
#endif
#include "Focus.hlsl"
#include "Fog.hlsl"
#include "Lighting.hlsl"
#include "Thin.hlsl"

struct VertexInput {
  float3 position : TEXCOORD0;
  float3 normal : TEXCOORD1;
  float4 color : TEXCOORD2; // a: emission
  float4 world0 : TEXCOORD3;
  float4 world1 : TEXCOORD4;
  float4 world2 : TEXCOORD5;
  float4 world3 : TEXCOORD6;
  float4 tint : TEXCOORD7; // a: opacity
};

struct VertexOutput {
  float4 position : SV_Position;
  float3 world : TEXCOORD0;
  float3 normal : TEXCOORD1;
  float4 color : TEXCOORD2;
  float4 shadow : TEXCOORD3;
  nointerpolation float opacity : TEXCOORD4;
};

struct ThinOutput {
  float4 position : SV_Position;
  nointerpolation float opacity : TEXCOORD0;
};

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
  return output;
}

float4 VSDepth(VertexInput input) : SV_Position {
  float4x4 model = float4x4(input.world0, input.world1, input.world2, input.world3);
  return mul(mul(float4(input.position, 1), model), ViewProjection);
}

void PSDepth() {
}

ThinOutput VSThin(VertexInput input) {
  ThinOutput output;
  output.position = VSDepth(input);
  output.opacity = input.tint.a;
  return output;
}

void PSThinShadow(ThinOutput input) {
  ThinShadow(input.position.xy, input.opacity);
}

void PSThinOcclusion(ThinOutput input) {
  ThinOcclusion(input.position.xy, input.opacity);
}

float4 PSMain(VertexOutput input) : SV_Target0 {
  float3 normal = normalize(input.normal);
  float occlusion = OcclusionMap.SampleLevel(OcclusionSampler, input.position.xy * Screen.xy, 0);
  float3 light = lerp(AmbientGround.rgb, AmbientSky.rgb, normal.y * 0.5 + 0.5) * occlusion;
  light += SunColor.rgb * saturate(dot(normal, SunDirection.xyz)) * SampleShadow(input.shadow, normal);
  light = AddLights(light, input.world, normal, true, occlusion);
  // The only place where the color is multiplied by the opacity.
  float4 color = float4(input.color.rgb * (light + input.color.a), 1) * input.opacity;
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
