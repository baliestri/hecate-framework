cbuffer Screen : register(b0, space1) {
  float4 Size; // xy: target size in pixels
};

Texture2D<float4> Image : register(t0, space2);
SamplerState ImageSampler : register(s0, space2);

struct QuadInput {
  float4 area : TEXCOORD0; // xy: top left, zw: size, in pixels
  float4 source : TEXCOORD1;
  float4 color : TEXCOORD2;
  float4 clip : TEXCOORD3; // xy: top left, zw: size, in pixels
  float radius : TEXCOORD4;
  float thickness : TEXCOORD5; // Of the outline, or 0 to fill the rectangle.
  uint corner : SV_VertexID;
};

struct QuadOutput {
  float4 position : SV_Position;
  float2 uv : TEXCOORD0;
  float2 offset : TEXCOORD1; // From the center of the rectangle, in pixels.
  nointerpolation float2 extent : TEXCOORD2;
  nointerpolation float4 color : TEXCOORD3;
  nointerpolation float radius : TEXCOORD4;
  nointerpolation float thickness : TEXCOORD5;
};

QuadOutput VSMain(QuadInput input) {
  static const float2 CORNERS[6] = {float2(0, 0), float2(1, 0), float2(0, 1), float2(0, 1), float2(1, 0), float2(1, 1)};
  float2 corner = CORNERS[input.corner];
  float2 pixel = input.area.xy + input.area.zw * corner;
  // Moving the corners to the clip area cuts the rectangle without changing what is inside.
  pixel = clamp(pixel, input.clip.xy, input.clip.xy + input.clip.zw);
  corner = (pixel - input.area.xy) / input.area.zw;
  QuadOutput output;
  output.position = float4(pixel / Size.xy * float2(2, -2) + float2(-1, 1), 0, 1);
  output.uv = input.source.xy + input.source.zw * corner;
  output.offset = input.area.zw * (corner - 0.5);
  output.extent = input.area.zw * 0.5;
  output.color = input.color;
  output.radius = input.radius;
  output.thickness = input.thickness;
  return output;
}

float4 PSMain(QuadOutput input) : SV_Target0 {
  float2 outside = abs(input.offset) - input.extent + input.radius;
  float distance = length(max(outside, 0)) + min(max(outside.x, outside.y), 0) - input.radius;
  // The colors of the image are already multiplied by its alpha.
  float4 color = Image.Sample(ImageSampler, input.uv) * float4(input.color.rgb * input.color.a, input.color.a);
  float coverage = saturate(0.5 - distance);
  if (input.thickness > 0) {
    coverage *= saturate(0.5 + distance + input.thickness);
  }

  return color * coverage;
}
