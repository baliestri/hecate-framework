cbuffer Camera : register(b0, space1) {
  row_major float4x4 ViewProjection;
  row_major float4x4 LightViewProjection;
};

cbuffer Lighting : register(b0, space3) {
  float4 SunDirection; // xyz: from surface to sun, w: side of a texel of the shadow map, as a depth of it
  float4 SunColor;
  float4 AmbientSky;
  float4 AmbientGround;
  float4 Screen; // xy: 1 / size, z: light count, w: 1 / shadow map size
  float4 LightPosition[8]; // w: radius
  float4 LightColor[8];
};

Texture2D<float> ShadowMap : register(t0, space2);
SamplerComparisonState ShadowSampler : register(s0, space2);
Texture2D<float> OcclusionMap : register(t1, space2);
SamplerState OcclusionSampler : register(s1, space2);

struct VertexInput {
  float3 position : TEXCOORD0;
  float3 normal : TEXCOORD1;
  float4 color : TEXCOORD2; // a: emission
  float4 world0 : TEXCOORD3;
  float4 world1 : TEXCOORD4;
  float4 world2 : TEXCOORD5;
  float4 world3 : TEXCOORD6;
  float4 tint : TEXCOORD7;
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
  output.world = world.xyz;
  output.normal = mul(input.normal / squaredScale, (float3x3)model);
  output.color = float4(input.color.rgb * input.tint.rgb, input.color.a);
  output.shadow = mul(world, LightViewProjection);
  return output;
}

float4 VSDepth(VertexInput input) : SV_Position {
  float4x4 model = float4x4(input.world0, input.world1, input.world2, input.world3);
  return mul(mul(float4(input.position, 1), model), ViewProjection);
}

void PSDepth() {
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

float4 PSMain(VertexOutput input) : SV_Target0 {
  float3 normal = normalize(input.normal);
  float occlusion = OcclusionMap.SampleLevel(OcclusionSampler, input.position.xy * Screen.xy, 0);
  float3 light = lerp(AmbientGround.rgb, AmbientSky.rgb, normal.y * 0.5 + 0.5) * occlusion;
  light += SunColor.rgb * saturate(dot(normal, SunDirection.xyz)) * SampleShadow(input.shadow, normal);
  for (int index = 0; index < (int)Screen.z; index++) {
    float3 offset = LightPosition[index].xyz - input.world;
    float distance = length(offset);
    float falloff = saturate(1 - pow(distance / LightPosition[index].w, 4));
    float attenuation = falloff * falloff / (1 + distance * distance);
    light += LightColor[index].rgb * saturate(dot(normal, offset / max(distance, 0.001))) * attenuation * occlusion;
  }
  return float4(input.color.rgb * (light + input.color.a), 1);
}
