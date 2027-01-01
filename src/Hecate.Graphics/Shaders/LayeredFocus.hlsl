// Blurs what is transparent by its own distance, apart from what is opaque. The scene was drawn twice over the same
// samples: with what is opaque, and then with everything. The difference between them is one layer with all that is
// transparent, whose colors are already multiplied by its opacity.

#include "DepthOfField.hlsl"

static const float ROUNDED = 0.3; // Weight below which the radius comes more from the pixels around, for the rounding.
#ifdef POLYGON
static const int POINTS = SAMPLES; // The corners need all of them.
#else
static const int POINTS = 24; // Of the disc. This layer has no small details that the other one keeps.
#endif
static const int FEW = 8; // Of the disc, for what does not need all of them.
static const float FAINT = 0.02; // Weight below which a point has the radius of what reaches a place.

struct Fragment {
  float4 color; // rgb: multiplied by the opacity, a: opacity
  float2 radius; // x: closer than the focus, y: farther, where 1 is the greatest one
  float weight; // How much the radius counts
};

// Every shader of this file has the same ones, after the ones of FindOpaque.
Texture2D<float4> Joined : register(t4, space2);
SamplerState JoinedSampler : register(s4, space2);
Texture2D<float4> LayerBlur : register(t5, space2);
SamplerState LayerBlurSampler : register(s5, space2);

// The layer with half of the size. First, the colors of what is blurred, and then the radii multiplied by the weight in
// XY, the weight in Z, and in W where what is opaque is: before the focus when it is less than zero. After the disc,
// the colors of what is closer than the focus, and of what is farther.
Texture2D<float4> First : register(t6, space2);
SamplerState FirstSampler : register(s6, space2);
Texture2D<float4> Second : register(t7, space2);
SamplerState SecondSampler : register(s7, space2);
Texture2D<float2> Around : register(t8, space2);
SamplerState AroundSampler : register(s8, space2);

float GetPlace(float2 blur) {
  return blur.y - blur.x;
}

// How much something that is transparent is seen, from the places of what is opaque and of itself, and not hidden
// behind it. One pixel of radius is not enough to say that it is behind, or the ground would hide what stands on it.
float GetSeen(float opaque, float own, float greatest) {
  return smoothstep(-2, -0.5, (opaque - own) * greatest);
}

// Returns what is transparent in a pixel.
// around: radii and weight of the pixels around it, for the ones that are almost not seen
Fragment LoadFragment(int2 place, float3 around) {
  float4 joined = Joined.Load(int3(place, 0));
  Fragment output;
  // Both have the same samples, so together they give the image without the effect again, also at the edges.
  output.color = float4(joined.rgb - Scene.Load(int3(place, 0)).rgb * joined.a, 1 - joined.a);
  float3 blur = LayerBlur.Load(int3(place, 0)).xyz;
  output.weight = blur.z;
  float2 radius = blur.xy + around.xy / max(around.z, 0.0001) * ROUNDED;
  output.radius = saturate(radius / (output.weight + ROUNDED));
  return output;
}

// Returns the average of 4 by 4 pixels, which has more bits than one of them. The place is the corner that the four
// ones of the center share.
float3 FindAround(float2 uv, float2 size) {
  float3 around = 0;
  for (int index = 0; index < 4; index++) {
    float2 place = uv + (float2(index % 2, index / 2) * 2 - 1) / size;
    around += LayerBlur.SampleLevel(LayerBlurSampler, place, 0).xyz;
  }
  return around / 4;
}

Layers PSLayeredReduce(Fullscreen input) {
  int2 size = (int2)GetSize(Scene);
  int2 first = (int2)floor(input.uv * size - 0.5);
  float3 around = FindAround(input.uv, size);
  Layers output;
  output.closer = output.farther = 0;
  for (int index = 0; index < 4; index++) {
    int2 place = clamp(first + int2(index % 2, index / 2), 0, size - 1);
    output.farther.w += GetPlace(Blur.Load(int3(place, 0))) / 4;
    if (around.z == 0) { continue; }

    Fragment found = LoadFragment(place, around);
    float amount = GetAmount((found.radius.x + found.radius.y) * GREATEST_RADIUS * size.y).x;
    output.closer += max(found.color, 0) * amount / 4;
    output.farther.xyz += float3(found.radius, 1) * (found.weight * amount / 4);
  }
  return output;
}

// Finds the greatest radii in each part of the image.
float2 PSLayeredReach(Fullscreen input) : SV_Target0 {
  float2 size = GetSize(Second);
  float2 side = abs(float2(ddx(input.uv.x), ddy(input.uv.y))) * size;
  int2 first = (int2)floor(input.uv * size - side / 2);
  int2 last = (int2)ceil(input.uv * size + side / 2);
  float2 reach = 0;
  for (int y = first.y; y < last.y; y++) {
    for (int x = first.x; x < last.x; x++) {
      float4 found = Second.Load(int3(x, y, 0));
      reach = max(reach, found.xy / max(found.z, 0.00001));
    }
  }
  return reach;
}

float2 PSLayeredSpread(Fullscreen input) : SV_Target0 {
  int2 size;
  Around.GetDimensions(size.x, size.y);
  float2 reach = 0;
  for (int y = -2; y <= 2; y++) {
    for (int x = -2; x <= 2; x++) {
      reach = max(reach, Around.Load(int3(clamp((int2)input.position.xy + int2(x, y), 0, size - 1), 0)));
    }
  }
  return reach;
}

// Finds what is sharp and transparent around something opaque and closer, whose edge lets it be seen. Nobody knows what
// is behind that edge, so what is next to it counts the most.
float4 FindBehind(float2 uv, float2 size, float radius) {
  int2 whole = (int2)GetSize(Scene);
  float greatest = GREATEST_RADIUS * whole.y;
  float4 color = 0;
  float weights = 0;
  for (int index = 0; index < POINTS; index++) {
    float2 offset = GetPoint(index, POINTS) * (radius * 1.25 + 1);
    int2 place = clamp((int2)floor((uv + offset / size) * whole), 0, whole - 1);
    float weight = GetSeen(GetPlace(Blur.Load(int3(place, 0))), 0, greatest) / pow(1 + dot(offset, offset), 2);
    Fragment found = LoadFragment(place, 0);
    color += max(found.color, 0) * (weight * (1 - GetAmount((found.radius.x + found.radius.y) * greatest).x));
    weights += weight;
  }
  return color / max(weights, 0.00001);
}

// Returns what is opaque, a little farther than the focus, and still in front of what is transparent with this radius:
// its color in RGB and how much of the place it covers in A. Its edge is as soft as in the image, because the points
// are weighted as in BlurFarther.
float4 FindFront(float2 uv, float2 size, float here, float radius) {
  float greatest = GREATEST_RADIUS * size.y;
  float4 front = float4(Scene.SampleLevel(SceneSampler, uv, 0).rgb, 1) * (1 - GetSeen(here, radius, greatest * 2));
  float weights = 1;
  for (int index = 0; index < FEW; index++) {
    float2 offset = GetPoint(index, FEW) * here * greatest;
    float2 place = uv + offset / size;
    float next = Second.SampleLevel(SecondSampler, place, 0).w;
    float weight = GetWeight(max(next, 0) * greatest, GetDistance(index, FEW, offset, here * greatest));
    float share = (1 - GetSeen(next, radius, greatest * 2)) * weight;
    front += float4(Scene.SampleLevel(SceneSampler, place, 0).rgb, 1) * share;
    weights += weight;
  }
  return front / weights;
}

// Blurs each side of the focus. A point covers what is around it, a smaller radius as much as a larger one, but in less
// space. The empty points have the radius of what reaches the place, so that the edges are as soft as it is.
Layers PSLayeredDisc(Fullscreen input) {
  float2 size = GetSize(First);
  float greatest = GREATEST_RADIUS * size.y;
  float here = Second.SampleLevel(SecondSampler, input.uv, 0).w;
  float2 around = Around.SampleLevel(AroundSampler, input.uv, 0);
  float reach = max(around.x, around.y) * greatest;
  Layers output;
  output.closer = output.farther = 0;
  if (reach >= 0.25) {
    reach = max(reach, 1);
    int index;
    float2 radii = 0;
    float2 found = 0;
    for (index = 0; index < FEW; index++) {
      float2 offset = GetPoint(index, FEW) * reach;
      float4 place = Second.SampleLevel(SecondSampler, input.uv + offset / size, 0);
      float closer = GetShare(place.x, place.y);
      float2 own = place.z * float2(closer, 1 - closer);
      float2 limit = max(place.xy / max(own, 0.00001) * greatest, 1);
      float2 weight = saturate(limit - GetDistance(index, FEW, offset, reach) + 0.5) / (limit * limit);
      radii += place.xy * weight;
      found += own * weight;
    }
    // These points are few, so they can miss what the other ones find. Without the radius of what is around, a point
    // alone would then be all that is there.
    radii = (radii + around * 0.000001) / (found + 0.000001);

    float2 weights = 0;
    float covered = 0; // Points where something opaque is in front of what is closer.
    for (index = 0; index < POINTS; index++) {
      float2 offset = GetPoint(index, POINTS) * reach;
      float4 color = First.SampleLevel(FirstSampler, input.uv + offset / size, 0);
      float4 place = Second.SampleLevel(SecondSampler, input.uv + offset / size, 0);
      float closer = GetShare(place.x, place.y);
      float2 own = place.z * float2(closer, 1 - closer);
      float2 radius = (place.xy + FAINT * radii) / (own + FAINT);
      float2 limit = max(radius * greatest, 1);
      float2 weight = saturate(limit - GetDistance(index, POINTS, offset, reach) + 0.5) / (limit * limit);
      // Nobody knows what is behind something opaque, which is not the same as nothing.
      float2 seen = float2(GetSeen(place.w, -radius.x, greatest * 2), GetSeen(place.w, radius.y, greatest * 2));
      weight *= seen * GetPointWeight(index, POINTS);
      output.closer += color * weight.x * closer;
      output.farther += color * weight.y * (1 - closer);
      weights += weight;
      covered += (1 - GetSeen(place.w, -radii.x, greatest * 2)) * GetPointWeight(index, POINTS);
    }
    output.closer *= (1 - covered / POINTS) / max(weights.x, 0.000001);
    output.farther /= max(weights.y, 0.000001);
    float amount = GetAmount(max(here, 0) * greatest * 2).x;
    if (amount > 0) {
      // The layer goes over an image that has this front mixed with what is behind the layer. Hiding the front too, and
      // giving its color back, leaves both edges right.
      float4 front = FindFront(input.uv, size, here, radii.y) * amount;
      output.farther.rgb = output.farther.rgb * (1 - front.a) + front.rgb * output.farther.a;
    }
  }

  // Only an edge lets anything be seen.
  float missing = GetAmount(max(-here, 0) * greatest * 2).x;
  if (missing > 0 && CloserBlur.SampleLevel(CloserBlurSampler, input.uv, 0).a < 0.995) {
    output.farther += FindBehind(input.uv, size, -here * greatest) * missing * (1 - output.farther.a);
  }
  return output;
}

// Hides the space between the points of the disc.
Layers PSLayeredFill(Fullscreen input) {
  static const int COUNT = 8;
  float2 size = GetSize(First);
  Layers output;
  output.closer = First.SampleLevel(FirstSampler, input.uv, 0);
  output.farther = Second.SampleLevel(SecondSampler, input.uv, 0);
  float2 around = Around.SampleLevel(AroundSampler, input.uv, 0) * GREATEST_RADIUS * size.y;
  if (max(around.x, around.y) < 0.25) { return output; }

  for (int index = 0; index < COUNT; index++) {
    float2 offset = GetPoint(index, COUNT) * 1.5 / sqrt((float)POINTS);
    output.closer += First.SampleLevel(FirstSampler, input.uv + offset * around.x / size, 0);
    output.farther += Second.SampleLevel(SecondSampler, input.uv + offset * around.y / size, 0);
  }
  output.closer /= COUNT + 1;
  output.farther /= COUNT + 1;
  return output;
}

// How much of what is farther and transparent is seen in a pixel, which can have a part of something opaque and sharp
// at an edge. The disc already knows about what is opaque and blurred.
float FindSeen(int2 place, int2 size, float radius) {
  float here = GetPlace(Blur.Load(int3(place, 0)));
  float least = here;
  float most = here;
  for (int index = 0; index < 9; index++) {
    float next = GetPlace(Blur.Load(int3(clamp(place + int2(index % 3, index / 3) - 1, 0, size - 1), 0)));
    least = min(least, next);
    most = max(most, next);
  }
  float greatest = GREATEST_RADIUS * size.y;
  float share = most > least ? (here - least) / (most - least) : 1;
  float seen = lerp(GetSeen(least, radius, greatest), GetSeen(most, radius, greatest), share);
  return lerp(seen, 1, GetAmount(abs(least) * greatest).x);
}

float GetGreatest(float4 color) {
  return max(color.a, max(color.r, max(color.g, color.b)));
}

float4 PSLayeredFocus(Fullscreen input) : SV_Target0 {
  int2 size = (int2)GetSize(Scene);
  int2 place = (int2)input.position.xy;
  Opaque opaque = FindOpaque(input);
  float hidden = opaque.closer.a;
  float3 behind = opaque.behind * opaque.left + opaque.farther * (1 - hidden - opaque.left);
  float4 closer = First.SampleLevel(FirstSampler, input.uv, 0);
  float4 farther = Second.SampleLevel(SecondSampler, input.uv, 0);
  float greatest = GetGreatest(farther);
  float weight = LayerBlur.Load(int3(place, 0)).z;
  if (max(weight, max(greatest, GetGreatest(closer))) == 0) { return float4(opaque.closer.rgb + behind, 1); }

  Fragment own = LoadFragment(place, FindAround((place / 2 * 2 + 1) / (float2)size, size));
  float amount = GetAmount((own.radius.x + own.radius.y) * GREATEST_RADIUS * size.y).x;
  float4 sharp = own.color * (1 - amount);

  // A part of the blur is of what is in the pixel itself, which adds up with its sharp part. Only the rest is something
  // else, in front of it or behind it, and can be hidden by what is opaque.
  float share = GetShare(own.radius.x, own.radius.y);
  if (greatest > 0) {
    float same = saturate(GetGreatest(own.color) * amount * (1 - share) / greatest);
    if (same < 1) { farther *= lerp(FindSeen(place, size, Around.SampleLevel(AroundSampler, input.uv, 0).y), 1, same); }
  }
  float2 other = max(float2(closer.a, farther.a) - float2(share, 1 - share) * amount * own.color.a, 0);
  farther *= 1 - sharp.a * other.y / max(farther.a, 0.0001);
  sharp *= 1 - other.x;
  farther *= 1 - other.x;

  // From the closest to the farthest: what is transparent and closer, what is opaque and closer, the rest of what is
  // transparent, and the rest of what is opaque.
  float3 color = closer.rgb + opaque.closer.rgb * (1 - closer.a) + (sharp.rgb + farther.rgb) * (1 - hidden);
  return float4(max(color + behind * saturate(1 - closer.a - sharp.a - farther.a), 0), 1);
}
