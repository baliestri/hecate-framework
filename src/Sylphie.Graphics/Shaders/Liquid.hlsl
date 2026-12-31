// The surface of a liquid, after what is solid and before what is transparent. It covers what is behind it by how much
// liquid there is in front of it.

#ifdef AIR
#include "Air.hlsl"
#define DEPTH_REGISTER t3
#define DEPTH_SAMPLER_REGISTER s3
#define LIGHTS_REGISTER t4
#define CELLS_REGISTER t5
#define LIQUID_REGISTER b2
#else
#define DEPTH_REGISTER t2
#define DEPTH_SAMPLER_REGISTER s2
#define LIGHTS_REGISTER t3
#define CELLS_REGISTER t4
#define LIQUID_REGISTER b1
#endif
#include "Focus.hlsl"
#include "Fog.hlsl"
#include "Lighting.hlsl"

cbuffer Camera : register(b0, space1) {
  row_major float4x4 ViewProjection;
  row_major float4x4 LightViewProjection;
};

cbuffer Liquid : register(LIQUID_REGISTER, space3) {
  float4 Height; // Gives the height of a point of the screen, which its weight divides
  float4 Weight;
  float4 Look; // x: clarity
};

Texture2D<float> SolidDepth : register(DEPTH_REGISTER, space2); // With one sample for each pixel, at its center
SamplerState DepthSampler : register(DEPTH_SAMPLER_REGISTER, space2);

struct VertexInput {
  float3 position : TEXCOORD0;
  float3 normal : TEXCOORD1;
  float4 color : TEXCOORD2; // a: emission
  float4 world0 : TEXCOORD3;
  float4 world1 : TEXCOORD4;
  float4 world2 : TEXCOORD5;
  float4 world3 : TEXCOORD6;
  float4 tint : TEXCOORD7; // a: how far to move it from the camera, as a part of the depth
};

struct VertexOutput {
  float4 position : SV_Position;
  float3 world : TEXCOORD0;
  float3 normal : TEXCOORD1;
  float4 color : TEXCOORD2;
  float4 shadow : TEXCOORD3;
};

VertexOutput VSMain(VertexInput input) {
  float4x4 model = float4x4(input.world0, input.world1, input.world2, input.world3);
  float3 squaredScale = float3(dot(input.world0.xyz, input.world0.xyz), dot(input.world1.xyz, input.world1.xyz),
                               dot(input.world2.xyz, input.world2.xyz));
  float4 world = mul(float4(input.position, 1), model);
  VertexOutput output;
  output.position = mul(world, ViewProjection);
  output.position.z += input.tint.a * output.position.w;
  output.world = world.xyz;
  output.normal = mul(input.normal / squaredScale, (float3x3)model);
  output.color = float4(input.color.rgb * input.tint.rgb, input.color.a);
  output.shadow = mul(world, LightViewProjection);
  return output;
}

// Much more than any scene has, for where there is nothing behind the liquid.
static const float ENDLESS = 1e30;

// Returns the meters of liquid over what a place of the screen shows, or -1 when that is in front of the surface.
float Measure(float2 pixel, float depth, float surface) {
  float2 place = pixel * Screen.xy;
  float behind = SolidDepth.SampleLevel(DepthSampler, place, 0);
  // What touches the surface is not in front of it, although its depth has other last digits.
  if (behind < depth - 0.00002) { return -1; }

  if (behind >= 1) { return ENDLESS; }

  float4 found = float4(place * float2(2, -2) + float2(-1, 1), behind, 1);
  return max(surface - dot(found, Height) / dot(found, Weight), 0);
}

// Returns the meters of liquid in front of what is behind a pixel.
float FindAmount(float4 position, float surface) {
  float amount = Measure(position.xy, position.z, surface);
  // The liquid is only in a part of the pixel, whose center shows the edge of something in front of it. A neighbor shows
  // what is behind the liquid. Without it, there would be a light line around what is in front.
  [branch] if (amount < 0) {
    amount = max(max(Measure(position.xy + float2(1, 0), position.z, surface),
                     Measure(position.xy - float2(1, 0), position.z, surface)),
                 max(Measure(position.xy + float2(0, 1), position.z, surface),
                     Measure(position.xy - float2(0, 1), position.z, surface)));
    if (amount < 0) { amount = ENDLESS; }
  }
  return amount;
}

float4 PSMain(VertexOutput input) : SV_Target0 {
  float hidden = 1;
  // One that hides everything has no depth to read.
  [branch] if (Look.x > 0) { hidden = 1 - exp(-FindAmount(input.position, input.world.y) / Look.x); }

  float3 normal = normalize(input.normal);
  float3 light = lerp(AmbientGround.rgb, AmbientSky.rgb, normal.y * 0.5 + 0.5);
  light += SunColor.rgb * saturate(dot(normal, SunDirection.xyz)) * SampleShadow(input.shadow, normal);
  light = AddLights(light, input.world, normal, true, 1);
  // What is behind already has its own fog and air, so these only cover the part of the liquid.
  float4 color = float4(input.color.rgb * (light + input.color.a), 1) * hidden;
  color = AddFog(color, FogColor.rgb, GetTransmittance(input.world, FogColor, FogPlane));
#ifdef AIR
  color = AddAir(color, input.position.xy, input.world);
#endif
  return color;
}

// The same with how much it is blurred, which takes the place of the one of what is behind.
FocusedColor PSFocused(VertexOutput input) {
  return AddBlur(PSMain(input), GetBlur(input.world, FocusPlane, FocusSettings));
}
