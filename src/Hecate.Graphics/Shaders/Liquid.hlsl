// The surface of a liquid, after what is solid and before what is transparent. It covers what is behind it by how much
// liquid there is in front of it, and has foam, ripples, and reflections of the lights.

#ifdef AIR
#include "Air.hlsl"
#define DEPTH_REGISTER t3
#define DEPTH_SAMPLER_REGISTER s3
#define IMAGE_REGISTER t4
#define IMAGE_SAMPLER_REGISTER s4
#define LIGHTS_REGISTER t5
#define CELLS_REGISTER t6
#define LIQUID_REGISTER b2
#else
#define DEPTH_REGISTER t2
#define DEPTH_SAMPLER_REGISTER s2
#define IMAGE_REGISTER t3
#define IMAGE_SAMPLER_REGISTER s3
#define LIGHTS_REGISTER t4
#define CELLS_REGISTER t5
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
  row_major float4x4 ToScreen;
  row_major float4x4 FromScreen;
  float4 Eye; // w: whether it is a place, and not a direction
  float4 Look; // x: clarity, y: foam, z: roughness of the foam, w: crests
  float4 Surface; // x: ripples, y: shine, z: emission, w: how many times the image repeats in each meter
  // x: how many pixels each meter has, or 0, y: meters that the pattern went along V, z: the same of the image, w: the
  // most meters that hide what is behind
  float4 Flow;
  float4 Turns[8]; // Cosine and sine of two in each
};

Texture2D<float> SolidDepth : register(DEPTH_REGISTER, space2); // With one sample for each pixel, at its center
SamplerState DepthSampler : register(DEPTH_SAMPLER_REGISTER, space2);
Texture2D<float4> Image : register(IMAGE_REGISTER, space2);
SamplerState ImageSampler : register(IMAGE_SAMPLER_REGISTER, space2);

struct VertexInput {
  float3 position : TEXCOORD0;
  float3 normal : TEXCOORD1;
  float4 color : TEXCOORD2; // a: foam
  float4 world0 : TEXCOORD3;
  float4 world1 : TEXCOORD4;
  float4 world2 : TEXCOORD5;
  float4 world3 : TEXCOORD6;
  float4 tint : TEXCOORD7; // a: how far to move it from the camera, as a part of the depth
  float2 place : TEXCOORD8; // In meters, with V to where the liquid goes
};

struct VertexOutput {
  float4 position : SV_Position;
  float3 world : TEXCOORD0;
  float3 normal : TEXCOORD1;
  float4 color : TEXCOORD2;
  float4 shadow : TEXCOORD3;
  float2 place : TEXCOORD4;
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
  output.place = input.place;
  return output;
}

// Much more than any scene has, for where there is nothing behind the liquid.
static const float ENDLESS = 1e30;

// A direction along which to measure, and how far along it the surface is.
struct Ruler {
  float4 along;
  float4 weight;
  float surface;
};

// Returns what measures from a point of the surface to what is behind it, along the normal. On a flat liquid, that is
// how deep it is.
Ruler GetRuler(float3 world, float3 normal) {
  Ruler ruler;
  ruler.along = mul(FromScreen, float4(normal, 0));
  ruler.weight = mul(FromScreen, float4(0, 0, 0, 1));
  ruler.surface = dot(world, normal);
  return ruler;
}

// Returns the meters of liquid over what a place of the screen shows, or -1 when that is in front of the surface.
float Measure(float2 place, float depth, Ruler ruler) {
  float behind = SolidDepth.SampleLevel(DepthSampler, place, 0);
  // What touches the surface is not in front of it, although its depth has other last digits.
  if (behind < depth - 0.00002) { return -1; }

  if (behind >= 1) { return ENDLESS; }

  float4 found = float4(place * float2(2, -2) + float2(-1, 1), behind, 1);
  return max(ruler.surface - dot(found, ruler.along) / dot(found, ruler.weight), 0);
}

// Returns the meters of liquid in front of what is behind a pixel.
float FindAmount(float4 position, Ruler ruler) {
  float amount = Measure(position.xy * Screen.xy, position.z, ruler);
  // The liquid is only in a part of the pixel, whose center shows the edge of something in front of it. A neighbor shows
  // what is behind the liquid. Without it, there would be a light line around what is in front.
  [branch] if (amount < 0) {
    amount = max(max(Measure((position.xy + float2(1, 0)) * Screen.xy, position.z, ruler),
                     Measure((position.xy - float2(1, 0)) * Screen.xy, position.z, ruler)),
                 max(Measure((position.xy + float2(0, 1)) * Screen.xy, position.z, ruler),
                     Measure((position.xy - float2(0, 1)) * Screen.xy, position.z, ruler)));
    if (amount < 0) { amount = ENDLESS; }
  }
  return amount;
}

// The meters after which the pattern repeats.
static const float PERIOD = 64;

uint Hash(int2 cell) {
  uint value = (uint)cell.x * 0x8DA6B343u ^ (uint)cell.y * 0xD8163841u;
  value = (value ^ value >> 15) * 0x2C1B3C6Du;
  value = (value ^ value >> 12) * 0x297A2D39u;
  return value ^ value >> 15;
}

// Returns to which side the noise grows at a corner of its cells, which turns with the time, to either side.
float2 GetCorner(int2 cell, int seed) {
  uint hash = Hash(cell + seed * 977);
  float4 pair = Turns[hash >> 1 & 7];
  float2 turn = hash & 1 ? pair.zw : pair.xy;
  // Any of the four quarters, and the other way around.
  turn = hash >> 8 & 1 ? turn.yx : turn;
  return float2(hash >> 9 & 1 ? -turn.x : turn.x, hash >> 10 & 1 ? -turn.y : turn.y);
}

// Returns a noise, about from -1 to 1, and in YZ how much it grows in each meter.
float3 GetNoise(float2 place, int cells, int seed) {
  float2 scaled = place * (cells / PERIOD);
  float2 cell = floor(scaled);
  float2 part = scaled - cell;
  // The noise repeats. The half keeps the division away from the integers, where it could fall on either side.
  int2 low = (int2)(cell - cells * floor((cell + 0.5) / cells));
  int2 high = (low + 1) * (int2)(low + 1 < cells);
  float2 mix = part * part * part * (part * (part * 6 - 15) + 10);
  float2 growth = 30 * part * part * (part * (part - 2) + 1);
  float2 a = GetCorner(low, seed);
  float2 b = GetCorner(int2(high.x, low.y), seed);
  float2 c = GetCorner(int2(low.x, high.y), seed);
  float2 d = GetCorner(high, seed);
  float atA = dot(a, part);
  float atB = dot(b, part - float2(1, 0));
  float atC = dot(c, part - float2(0, 1));
  float atD = dot(d, part - float2(1, 1));
  float both = atA - atB - atC + atD;
  float2 slope = a + mix.x * (b - a) + mix.y * (c - a) + mix.x * mix.y * (a - b - c + d)
    + growth * (mix.yx * both + float2(atB, atC) - atA);
  return float3(atA + mix.x * (atB - atA) + mix.y * (atC - atA) + mix.x * mix.y * both, slope * (cells / PERIOD)) * 1.4;
}

// Adds what the point lights give to a surface, and what it reflects of them.
void AddLights(inout float3 light, inout float3 shine, float3 world, float3 normal, float3 eye) {
  uint2 range = FindLights(world);
  for (uint index = range.x; index < range.y; index++) {
    uint address = Cells.Load(index * 4) * 32;
    float4 position = asfloat(Lights.Load4(address)); // w: radius
    float3 offset = position.xyz - world;
    float distance = length(offset);
    if (distance >= position.w) { continue; }

    float3 color = asfloat(Lights.Load3(address + 16)) * GetAttenuation(distance, position.w);
    float3 direction = offset / max(distance, 0.001);
    light += color * saturate(dot(normal, direction));
    // A reflection does not get as weak with the distance as the light that it is of.
    if (Surface.y > 0) {
      shine += color * (1 + distance * distance) / (1 + distance) * 0.6 *
        pow(saturate(dot(normal, normalize(direction + eye))), 60);
    }
  }
}

// Returns how much foam is where the pattern is close to zero, which makes lines, in some places of the liquid.
float GetCrests(float2 course, float crests, float3 large, float3 small) {
  float3 waves = large * 0.75 + small * 0.6;
  float away = abs(waves.x);
  // A line has at least the width of a square, or it would have gaps.
  if (Flow.x > 0) { away = max(away - length(waves.yz) * 0.4 / Flow.x, 0); }

  float crest = 1 - away * lerp(14, 2.5, crests);
  [branch] if (crest <= 0) { return 0; }

  crest *= saturate(GetNoise(course + 17, 24, 2).x * 1.6 + lerp(-0.2, 0.9, crests)) * 1.6;
  return (Flow.x > 0 ? step(0.45, crest) : smoothstep(0.15, 0.75, crest)) * lerp(0.35, 0.8, crests);
}

// Returns how much foam is where something touches the liquid.
float GetEdge(float2 place, float amount, float roughness, float small) {
  [branch] if (amount >= Look.y * (1 + 1.5 * roughness)) { return 0; }

  float reach = Look.y;
  [branch] if (roughness > 0) { reach *= 1 + roughness * (GetNoise(place + 5, 128, 3).x * 1.1 + small * 0.4); }

  return 0.85 * (Flow.x > 0 ? step(amount, reach) : 1 - smoothstep(reach * 0.75, reach, amount));
}

float4 PSMain(VertexOutput input) : SV_Target0 {
  float3 normal = normalize(input.normal);
  // What a meter along each coordinate of the mesh is in the world. A mesh without coordinates has no pattern.
  float2 px = ddx(input.place);
  float2 py = ddy(input.place);
  float area = px.x * py.y - py.x * px.y;
  bool hasPattern = area != 0;
  float3 across = hasPattern ? (ddx(input.world) * py.y - ddy(input.world) * px.y) / area : 0;
  float3 along = hasPattern ? (ddy(input.world) * px.x - ddx(input.world) * py.x) / area : 0;

  float3 normalX = ddx(input.normal);
  float3 normalY = ddy(input.normal);
  float2 foamGrowth = float2(ddx(input.color.a), ddy(input.color.a));

  float2 place = input.place;
  float moreFoam = input.color.a;
  float amount = -1;
  [branch] if (Flow.x > 0 && hasPattern) {
    // All of a square shows what its middle does.
    place = (floor(place * Flow.x) + 0.5) / Flow.x;
    float2 away = place - input.place;
    float3 middle = input.world + across * away.x + along * away.y;
    // The same way, in pixels of the screen.
    float2 steps = float2(away.x * py.y - away.y * py.x, away.y * px.x - away.x * px.y) / area;
    moreFoam += dot(foamGrowth, steps);
    [branch] if (Look.x > 0) {
      float4 found = mul(float4(middle, 1), ToScreen);
      amount = Measure(found.xy / found.w * float2(0.5, -0.5) + 0.5, found.z / found.w, GetRuler(middle, normalize(input.normal + normalX * steps.x + normalY * steps.y)));
    }
  }

  // One that hides everything has no depth to read.
  float hidden = 1;
  [branch] if (Look.x > 0) {
    if (amount < 0) { amount = FindAmount(input.position, GetRuler(input.world, normal)); }

    hidden = 1 - exp(-min(amount, Flow.w) / Look.x);
  }

  // What is seen here comes from where V is less. The foam at the edges stays where it is.
  float2 course = place - float2(0, Flow.y);
  float crests = lerp(Look.w, 1, saturate(moreFoam));
  float3 large = 0;
  float3 small = 0;
  [branch] if (hasPattern && Surface.x + crests > 0) {
    large = GetNoise(course, 80, 0);
    small = GetNoise(course, 192, 1);
  }

  float3 wavy = normal;
  [branch] if (hasPattern && Surface.x > 0) {
    float2 slope = (large.yz * 0.07 + small.yz * 0.03) * Surface.x * 2.2;
    wavy = normalize(normal - normalize(across) * slope.x - normalize(along) * slope.y);
  }

  float3 eye = Eye.w > 0 ? normalize(Eye.xyz - input.world) : Eye.xyz;
  float sun = SampleShadow(input.shadow, normal);
  float3 light = lerp(AmbientGround.rgb, AmbientSky.rgb, normal.y * 0.5 + 0.5);
  light += SunColor.rgb * saturate(dot(wavy, SunDirection.xyz)) * sun;
  float3 shine = 0;
  AddLights(light, shine, input.world, wavy, eye);
  [branch] if (Surface.y > 0) {
    shine += SunColor.rgb * sun * 2.5 * pow(saturate(dot(wavy, normalize(SunDirection.xyz + eye))), 220);
    if (Flow.x > 0) {
      // All of the color in the same steps, or each part of it would end in another place.
      float most = max(shine.r, max(shine.g, shine.b));
      shine *= floor(most * 4 + 0.5) / 4 / max(most, 0.001);
    }
  }

  float3 surface = input.color.rgb * Image.SampleLevel(ImageSampler, (place - float2(0, Flow.z)) * Surface.w, 0).rgb;
  surface *= 1 + (large.x * 0.7 + small.x * 0.3) * Surface.x * 0.5;
  float emission = Surface.z;
  // What is behind already has its own fog and air, so these only cover the part of the liquid.
  float4 color = float4(surface * (light + emission), 1) * hidden;

  float foam = 0;
  [branch] if (hasPattern && crests > 0) { foam = GetCrests(course, crests, large, small); }

  [branch] if (Look.x > 0 && Look.y > 0) {
    foam = max(foam, GetEdge(place, amount, hasPattern ? Look.z : 0, small.x));
  }

  // The one of a liquid with light of its own is a brighter part of it.
  float3 white = lerp(float3(0.86, 0.95, 0.96) * light, surface * (light + emission * 2.2), saturate(emission));
  color = lerp(color, float4(white, 1), foam);
  color.rgb += shine * Surface.y * (1 - foam);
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
