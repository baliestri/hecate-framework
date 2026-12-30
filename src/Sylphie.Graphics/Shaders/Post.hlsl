cbuffer Post : register(b0, space3) {
  row_major float4x4 Projection;
  row_major float4x4 InverseProjection;
  float4 Texel; // xy: step of the blur, or the part of the source that the window shows, zw: blur direction
  float4 Settings; // x: occlusion radius, y: occlusion strength, z: bloom threshold, w: bloom strength
  float4 Filter; // xyz: what multiplies the colors, w: how much of the color tables is used
  float4 Grading; // x: contrast, y: saturation, where 1 changes nothing, z: how much of the second color table is used
};

Texture2D<float4> Source : register(t0, space2);
SamplerState SourceSampler : register(s0, space2);
Texture2D<float4> Bloom : register(t1, space2);
SamplerState BloomSampler : register(s1, space2);
Texture3D<float4> Table : register(t2, space2);
SamplerState TableSampler : register(s2, space2);
Texture3D<float4> SecondTable : register(t3, space2);
SamplerState SecondTableSampler : register(s3, space2);

struct Fullscreen {
  float4 position : SV_Position;
  float2 uv : TEXCOORD0;
};

Fullscreen VSMain(uint id : SV_VertexID) {
  Fullscreen output;
  output.uv = float2((id << 1) & 2, id & 2);
  output.position = float4(output.uv * float2(2, -2) + float2(-1, 1), 0, 1);
  return output;
}

float3 ReadViewPosition(float2 uv) {
  float depth = Source.SampleLevel(SourceSampler, uv, 0).r;
  float4 view = mul(float4(uv * float2(2, -2) + float2(-1, 1), depth, 1), InverseProjection);
  return view.xyz / view.w;
}

float4 PSOcclusion(Fullscreen input) : SV_Target0 {
  float3 origin = ReadViewPosition(input.uv);
  float3 normal = normalize(cross(ddy(origin), ddx(origin)));
  normal = normal.z < 0 ? -normal : normal;
  float angle = frac(52.9829189 * frac(dot(input.position.xy, float2(0.06711056, 0.00583715)))) * 6.2831853;
  float blocked = 0;
  for (int index = 0; index < 16; index++) {
    float turn = angle + index * 2.3999632;
    float height = (index + 0.5) / 16;
    float3 direction = float3(cos(turn) * sqrt(1 - height * height), sin(turn) * sqrt(1 - height * height), height);
    direction = dot(direction, normal) < 0 ? -direction : direction;
    float3 position = origin + normal * 0.02 + direction * Settings.x * lerp(0.15, 1, height);
    float4 clip = mul(float4(position, 1), Projection);
    float3 found = ReadViewPosition(clip.xy / clip.w * float2(0.5, -0.5) + 0.5);
    float gap = found.z - position.z;
    blocked += gap > 0.02 ? smoothstep(1, 0, gap / (Settings.x * 2)) : 0;
  }
  return saturate(1 - blocked / 16 * Settings.y);
}

float4 PSBright(Fullscreen input) : SV_Target0 {
  float3 color = Source.SampleLevel(SourceSampler, input.uv, 0).rgb;
  float peak = max(color.r, max(color.g, color.b));
  return float4(color * max(peak - Settings.z, 0) / max(peak, 0.0001), 1);
}

float4 PSBlur(Fullscreen input) : SV_Target0 {
  static const float WEIGHTS[5] = {0.227027, 0.194595, 0.121622, 0.054054, 0.016216};
  float4 color = Source.SampleLevel(SourceSampler, input.uv, 0) * WEIGHTS[0];
  for (int index = 1; index < 5; index++) {
    float2 offset = Texel.xy * Texel.zw * index;
    color += Source.SampleLevel(SourceSampler, input.uv + offset, 0) * WEIGHTS[index];
    color += Source.SampleLevel(SourceSampler, input.uv - offset, 0) * WEIGHTS[index];
  }
  return color;
}

// Stretches the finished scene to the window. The colors are already the ones of the screen, and mixing them as they are
// makes an even line between what is bright and what is dark.
float4 PSStretch(Fullscreen input) : SV_Target0 {
  return float4(Source.SampleLevel(SourceSampler, input.uv * Texel.xy, 0).rgb, 1);
}

// Takes the linear colors of the scene to the ones of the screen.
float4 MapTones(float3 color) {
  color = saturate(color * (2.51 * color + 0.03) / (color * (2.43 * color + 0.59) + 0.14));
  float3 encoded = lerp(color * 12.92, 1.055 * pow(color, 1 / 2.4) - 0.055, step(0.0031308, color));
  return float4(encoded, 1);
}

float4 PSComposite(Fullscreen input) : SV_Target0 {
  float3 color = Source.SampleLevel(SourceSampler, input.uv, 0).rgb;
  color += Bloom.SampleLevel(BloomSampler, input.uv, 0).rgb * Settings.w;
  return MapTones(color);
}

// The same with the colors changed. They can still be above 1, because tone mapping comes after.
float4 ComposeGraded(float2 uv) {
  static const float MIDDLE_GRAY = 0.18;
  static const float3 LUMINANCE = float3(0.2126, 0.7152, 0.0722);
  float3 color = Source.SampleLevel(SourceSampler, uv, 0).rgb;
  color += Bloom.SampleLevel(BloomSampler, uv, 0).rgb * Settings.w;
  color *= Filter.rgb;
  // Without the smallest value, black with the least contrast would be zero to the power of zero.
  color = MIDDLE_GRAY * pow(max(color, 0.000001) / MIDDLE_GRAY, Grading.x);
  color = max(lerp(dot(color, LUMINANCE), color, Grading.y), 0);
  return MapTones(color);
}

float4 PSGradedComposite(Fullscreen input) : SV_Target0 {
  return ComposeGraded(input.uv);
}

// The first and the last colors of a table are at the centers of its first and last texels, and not at its edges.
float3 LookUp(Texture3D<float4> table, SamplerState tableSampler, float3 color) {
  float3 size;
  table.GetDimensions(size.x, size.y, size.z);
  return table.SampleLevel(tableSampler, (color * (size - 1) + 0.5) / size, 0).rgb;
}

// The same with tables that say the final color for each one of the screen.
float4 PSTabledComposite(Fullscreen input) : SV_Target0 {
  float3 color = saturate(ComposeGraded(input.uv).rgb);
  float3 found = LookUp(Table, TableSampler, color);
  // A single table is read only once.
  [branch]
  if (Grading.z > 0) {
    found = lerp(found, LookUp(SecondTable, SecondTableSampler, color), Grading.z);
  }
  return float4(lerp(color, found, Filter.w), 1);
}
