#define EDGE 0.75 // Of an image of distances, as in DistanceField.
#define SAMPLES 8 // Of the blur, where 4 would be wrong by up to 7 levels of 255, and 8 by up to 3.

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
  float4 radii : TEXCOORD4; // Top left, top right, bottom right, and bottom left.
  float4 endColor : TEXCOORD5;
  float4 shadow : TEXCOORD6; // xy: offset, z: blur, w: spread, in pixels
  float4 shape : TEXCOORD7; // xy: direction of the gradient, z: thickness of the outline, w: 1 to draw only outside
  float range : TEXCOORD8; // Distance between the ends of an image of distances, in pixels, or 0 for other images.
  uint corner : SV_VertexID;
};

// Each value that goes from the vertex to the pixel has a cost, even when it is 0, so the ones that are the same in the
// whole rectangle go together, with 16 bits each.
struct QuadOutput {
  float4 position : SV_Position;
  float4 place : TEXCOORD0; // xy: place in the image, zw: from the center of the rectangle, in pixels
  nointerpolation uint4 colors : TEXCOORD1; // Of the start and of the end, already multiplied by their opacity.
  nointerpolation uint4 edges : TEXCOORD2; // xy: radii, as parts of half of the smallest side, zw: shadow
  // xy: half of the size, in pixels, zw: direction, thickness, and hollow, or the range as a negative number
  nointerpolation uint4 shape : TEXCOORD3;
};

uint2 Pack(float4 values) {
  uint4 bits = f32tof16(values);
  return bits.xy | bits.zw << 16;
}

float4 Unpack(uint2 bits) {
  return f16tof32(uint4(bits & 0xFFFF, bits >> 16));
}

uint2 PackParts(float4 values) {
  uint4 bits = uint4(saturate(values) * 65535 + 0.5);
  return bits.xy | bits.zw << 16;
}

float4 UnpackParts(uint2 bits) {
  return float4(bits & 0xFFFF, bits >> 16) / 65535;
}

QuadOutput VSMain(QuadInput input) {
  static const float2 CORNERS[6] = {float2(0, 0), float2(1, 0), float2(0, 1), float2(0, 1), float2(1, 0), float2(1, 1)};
  float2 corner = CORNERS[input.corner];
  // An image of distances already has the space around the character.
  float reach = input.range > 0 ? 0 : input.shadow.z + input.shadow.w;
  float2 pixel = input.area.xy + input.area.zw * corner + input.shadow.xy + reach * (corner * 2 - 1);
  // Moving the corners to the clip area cuts the rectangle without changing what is inside.
  pixel = clamp(pixel, input.clip.xy, input.clip.xy + input.clip.zw);
  corner = (pixel - input.area.xy) / input.area.zw;
  QuadOutput output;
  output.position = float4(pixel / Size.xy * float2(2, -2) + float2(-1, 1), 0, 1);
  float2 extent = input.area.zw * 0.5;
  output.place = float4(input.source.xy + input.source.zw * corner, input.area.zw * (corner - 0.5));
  // Multiplied here, the invisible end of a gradient does not tint it.
  output.colors = uint4(PackParts(float4(input.color.rgb * input.color.a, input.color.a)),
    PackParts(float4(input.endColor.rgb * input.endColor.a, input.endColor.a)));
  output.edges = uint4(PackParts(input.radii / min(extent.x, extent.y)), Pack(input.shadow));
  float4 shape = float4(input.shape.xyz, input.range > 0 ? -input.range : input.shape.w);
  output.shape = uint4(asuint(extent), Pack(shape));
  return output;
}

// Returns the radii of the corners at the left and at the right, on the side of a point.
float2 GetRadii(float4 radii, float y) {
  return y > 0 ? radii.wz : radii.xy;
}

float GetDistance(float2 offset, float2 extent, float4 radii) {
  float2 sides = GetRadii(radii, offset.y);
  float radius = offset.x > 0 ? sides.y : sides.x;
  float2 outside = abs(offset) - extent + radius;
  return length(max(outside, 0)) + min(max(outside.x, outside.y), 0) - radius;
}

// Integral of a normal curve, from an approximation of the error function.
float2 Integrate(float2 x, float deviation) {
  x /= deviation * sqrt(2);
  float2 size = abs(x);
  float2 divisor = 1 + (0.278393 + (0.230389 + 0.078108 * size * size) * size) * size;
  divisor *= divisor;
  return 0.5 + 0.5 * sign(x) * (1 - 1 / (divisor * divisor));
}

// Blurs a rectangle with rounded corners. The rows have an exact answer, and only what is between them is sampled.
// From "Fast Rounded Rectangle Shadows", by Evan Wallace.
float GetBlurred(float2 offset, float2 extent, float4 radii, float blur) {
  float deviation = blur / 3; // Less than half a level of 255 is left where the rectangle ends.
  float low = clamp(-blur, offset.y - extent.y, offset.y + extent.y);
  float high = clamp(blur, offset.y - extent.y, offset.y + extent.y);
  float size = (high - low) / SAMPLES;
  float coverage = 0;
  for (int index = 0; index < SAMPLES; index++) {
    float distance = low + size * (index + 0.5);
    float row = offset.y - distance;
    float2 sides = GetRadii(radii, row);
    float2 inside = min(extent.y - sides - abs(row), 0);
    float2 ends = extent.x - sides + sqrt(max(sides * sides - inside * inside, 0));
    float2 area = Integrate(offset.x + float2(ends.x, -ends.y), deviation);
    coverage += (area.x - area.y) * exp(-distance * distance / (2 * deviation * deviation));
  }

  return coverage * size / (deviation * sqrt(2 * 3.14159265));
}

// Returns an outline or a shadow around the character whose distances are in the image.
float4 GetAround(QuadOutput input, float range) {
  float2 shadow = Unpack(input.edges.zw).zw;
  float distance = (EDGE - Image.Sample(ImageSampler, input.place.xy).a) * range - shadow.y;
  float coverage = shadow.x > 0 ? 1 - smoothstep(0, shadow.x, distance) : saturate(0.5 - distance);
  return UnpackParts(input.colors.xy) * coverage;
}

float4 PSMain(QuadOutput input) : SV_Target0 {
  float4 shape = Unpack(input.shape.zw);
  [branch]
  if (shape.w < 0) {
    return GetAround(input, -shape.w);
  }

  float2 place = input.place.zw;
  float2 size = asfloat(input.shape.xy);
  float4 corners = UnpackParts(input.edges.xy) * min(size.x, size.y);
  float4 shadow = Unpack(input.edges.zw);
  float2 offset = place - shadow.xy;
  float2 extent = size + shadow.w;
  // A corner without a radius stays sharp when the rectangle grows.
  float4 radii = select(corners > 0, max(corners + shadow.w, 0), 0);
  float coverage;
  if (shadow.z > 0) {
    coverage = GetBlurred(offset, extent, radii, shadow.z);
  }
  else {
    float distance = GetDistance(offset, extent, radii);
    coverage = saturate(0.5 - distance);
    if (shape.z > 0) {
      coverage *= saturate(0.5 + distance + shape.z);
    }
  }

  if (shape.w > 0) {
    coverage *= saturate(0.5 + GetDistance(place, size, corners));
  }

  // A slow change of color shows its steps on a screen with 256 levels, unless each pixel is up to half a level away.
  // From "Next Generation Post Processing in Call of Duty: Advanced Warfare", by Jorge Jimenez.
  bool isSmooth = shadow.z > 0 || any(input.colors.xy != input.colors.zw);
  float noise = frac(52.9829189 * frac(dot(input.position.xy, float2(0.06711056, 0.00583715)))) - 0.5;
  float amount = saturate(0.5 + dot(place / size, shape.xy) * 0.5);
  float4 color = lerp(UnpackParts(input.colors.xy), UnpackParts(input.colors.zw), amount);
  color *= Image.Sample(ImageSampler, input.place.xy) * coverage;
  color.rgb += isSmooth ? noise * color.a / 255 : 0;
  return color;
}
