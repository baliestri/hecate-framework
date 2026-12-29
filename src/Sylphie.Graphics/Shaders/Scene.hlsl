cbuffer Camera : register(b0, space1) {
  row_major float4x4 ViewProjection;
  row_major float4x4 LightViewProjection;
};

cbuffer Lighting : register(b0, space3) {
  float4 SunDirection; // xyz: from surface to sun, w: side of a texel of the shadow map, as a depth of it
  float4 SunColor;
  float4 AmbientSky;
  float4 AmbientGround;
  float4 Screen; // xy: 1 / size, z: rows of the grid, w: 1 / shadow map size
  float4 Grid; // xy: X and Z of the first cell of the lights, z: 1 / side of a cell, w: columns
};

Texture2D<float> ShadowMap : register(t0, space2);
SamplerComparisonState ShadowSampler : register(s0, space2);
Texture2D<float> OcclusionMap : register(t1, space2);
SamplerState OcclusionSampler : register(s1, space2);
ByteAddressBuffer Lights : register(t2, space2); // For each light, its position and radius, and then its color.
ByteAddressBuffer Cells : register(t3, space2); // Where the list of each cell starts and ends, and then the lists.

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

// Leaves out a part of the texels, as large as what is missing in the opacity. Each square of 5 by 5 has every threshold
// once, wherever it starts. The filter of the shadows is as large, so it finds the same amount in every position.
void PSThinShadow(ThinOutput input) {
  uint2 place = (uint2)input.position.xy;
  uint threshold = (place.x + place.y * 2) % 5 * 5 + (place.x * 2 + place.y) % 5;
  clip(input.opacity - (threshold + 0.5) / 25);
}

// The same for what the occlusion reads. It compares neighbor pixels, which stay together in blocks of 2 by 2.
void PSThinOcclusion(ThinOutput input) {
  static const uint THRESHOLDS[16] = {0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5};
  uint2 place = (uint2)input.position.xy / 2 % 4;
  clip(input.opacity - (THRESHOLDS[place.y * 4 + place.x] + 0.5) / 16);
}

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

float4 PSMain(VertexOutput input) : SV_Target0 {
  float3 normal = normalize(input.normal);
  float occlusion = OcclusionMap.SampleLevel(OcclusionSampler, input.position.xy * Screen.xy, 0);
  float3 light = lerp(AmbientGround.rgb, AmbientSky.rgb, normal.y * 0.5 + 0.5) * occlusion;
  light += SunColor.rgb * saturate(dot(normal, SunDirection.xyz)) * SampleShadow(input.shadow, normal);
  uint2 range = FindLights(input.world);
  for (uint index = range.x; index < range.y; index++) {
    uint address = Cells.Load(index * 4) * 32;
    float4 position = asfloat(Lights.Load4(address)); // w: radius
    float3 color = asfloat(Lights.Load3(address + 16));
    float3 offset = position.xyz - input.world;
    float distance = length(offset);
    float falloff = saturate(1 - pow(distance / position.w, 4));
    float attenuation = falloff * falloff / (1 + distance * distance);
    light += color * saturate(dot(normal, offset / max(distance, 0.001))) * attenuation * occlusion;
  }
  // The only place where the color is multiplied by the opacity.
  return float4(input.color.rgb * (light + input.color.a), 1) * input.opacity;
}
