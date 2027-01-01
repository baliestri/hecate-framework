// Blurs what the scene marked as out of focus. What is closer than the focus and what is not stay in two layers until the
// end, because they go over the rest in different ways: the closer one spreads over anything, and the farther one never
// over what is in front of it. Both have half of the size, with the radius in A and the colors multiplied by it, so that a
// point between two of them takes the color of the one that is more blurred.

static const float GREATEST_RADIUS = 0.02; // Part of the height of the image, as in DepthOfField.cs.
static const float SHARP = 0.002; // Radius of what is sharp in the farther layer, for its color to have a small weight.
static const int SAMPLES = 48;

struct Fullscreen {
  float4 position : SV_Position;
  float2 uv : TEXCOORD0;
};

struct Layers {
  float4 closer : SV_Target0;
  float4 farther : SV_Target1;
};

Texture2D<float4> Scene : register(t0, space2);
SamplerState SceneSampler : register(s0, space2);
Texture2D<float2> Blur : register(t1, space2);
SamplerState BlurSampler : register(s1, space2);

Texture2D<float4> Closer : register(t0, space2);
SamplerState CloserSampler : register(s0, space2);
Texture2D<float4> Farther : register(t1, space2);
SamplerState FartherSampler : register(s1, space2);
Texture2D<float> Reach : register(t2, space2);
SamplerState ReachSampler : register(s2, space2);

Texture2D<float> Parts : register(t0, space2);
SamplerState PartsSampler : register(s0, space2);

Texture2D<float4> CloserBlur : register(t2, space2);
SamplerState CloserBlurSampler : register(s2, space2);
Texture2D<float4> FartherBlur : register(t3, space2);
SamplerState FartherBlurSampler : register(s3, space2);

float2 GetSize(Texture2D<float4> image) {
  float2 size;
  image.GetDimensions(size.x, size.y);
  return size;
}

// How much of a pixel is replaced by the blurred image, from its radius in pixels.
float2 GetAmount(float2 radius) {
  return smoothstep(0.5, 2, radius);
}

// How much of a point is of what is closer, when both sides of the focus are mixed in it.
float GetShare(float closer, float farther) {
  return closer / max(closer + farther, 0.0001);
}

// Returns whether something closer starts between pixels that have these radii, and not only a surface that gets closer.
float FindEdge(float least, float most, float height) {
  return smoothstep(0.5, 1.5, (most - least) * GREATEST_RADIUS * height);
}

// Divides the image into the two layers.
Layers PSReduce(Fullscreen input) {
  int2 size = (int2)GetSize(Scene);
  int2 first = (int2)floor(input.uv * size - 0.5);
  float2 blur[16];
  float2 least = 1;
  float2 most = 0;
  int index;
  for (index = 0; index < 16; index++) {
    blur[index] = Blur.Load(int3(clamp(first + int2(index % 4, index / 4) - 1, 0, size - 1), 0));
    least = min(least, blur[index]);
    most = max(most, blur[index]);
  }

  // At the edge of something sharp, multisampling mixed its color with the one of the background. Those pixels have a
  // smaller radius than the ones next to them, and stay out.
  float2 edge = (1 - GetAmount(least * GREATEST_RADIUS * size.y)) * (most - least > 0.004);
  float isEdge = FindEdge(least.x, most.x, size.y);
  float3 closer = 0;
  float3 farther = 0;
  float2 weights = 0;
  float2 radii = 0;
  for (index = 0; index < 4; index++) {
    int2 offset = int2(index % 2, index / 2);
    float2 radius = blur[(offset.y + 1) * 4 + offset.x + 1];
    float blurred = GetShare(radius.x, radius.y) * GetAmount(radius.x * GREATEST_RADIUS * size.y).x;
    float3 color = Scene.Load(int3(clamp(first + offset, 0, size - 1), 0)).rgb;
    float2 share = (radius - least) / max(most - least, 0.0001);
    radius *= lerp(1, smoothstep(0.6, 1, share), edge);
    float2 weight = radius;
    // What is sharp also stays in the farther layer, for the places that only something closer covers.
    weight.y += SHARP * (1 - blurred) * (1 - isEdge * saturate(share.x * 8));
    closer += color * weight.x;
    farther += color * weight.y;
    weights += weight;
    radii += radius * weight;
  }

  radii /= max(weights, 0.000001);
  // Less than that is a place where the color behind something closer is only known in part.
  radii.y = max(radii.y, SHARP * saturate(weights.y / (4 * SHARP)));
  Layers output;
  output.closer = float4(closer / max(weights.x, 0.000001) * radii.x, radii.x);
  output.farther = float4(farther / max(weights.y, 0.000001) * radii.y, radii.y);
  return output;
}

// Finds the greatest radius of what is closer in each part of the image.
float PSReach(Fullscreen input) : SV_Target0 {
  float2 size = GetSize(Closer);
  float2 side = abs(float2(ddx(input.uv.x), ddy(input.uv.y))) * size;
  int2 first = (int2)floor(input.uv * size - side / 2);
  int2 last = (int2)ceil(input.uv * size + side / 2);
  float reach = 0;
  for (int y = first.y; y < last.y; y++) {
    for (int x = first.x; x < last.x; x++) { reach = max(reach, Closer.Load(int3(x, y, 0)).a); }
  }
  return reach;
}

// Takes it to the parts around, which is how far it can go.
float PSSpread(Fullscreen input) : SV_Target0 {
  int2 size;
  Parts.GetDimensions(size.x, size.y);
  float reach = 0;
  for (int y = -2; y <= 2; y++) {
    for (int x = -2; x <= 2; x++) {
      reach = max(reach, Parts.Load(int3(clamp((int2)input.position.xy + int2(x, y), 0, size - 1), 0)));
    }
  }
  return reach;
}

#ifdef POLYGON

// The points of ShapePoints.cs, 48 and then 8. xy: place, z: size of the polygon that reaches it, w: how much it counts.
cbuffer Shape : register(b0, space3) {
  float4 Points[56];
};

float4 FindPoint(int index, int count) {
  return Points[count == SAMPLES ? index : SAMPLES + index];
}

// Returns a point of a polygon with the area of a disc with a radius of 1.
float2 GetPoint(int index, int count) {
  return FindPoint(index, count).xy;
}

// Returns the radius that the blur of a point needs to reach a place, which is not the distance between both: the
// corners of a polygon are farther than its sides.
// offset: the point of this index, multiplied by the scale
float GetDistance(int index, int count, float2 offset, float scale) {
  return FindPoint(index, count).z * scale;
}

// Returns how much a point counts, which is around 1. Without it, six sides or more would make a light larger.
float GetPointWeight(int index, int count) {
  return FindPoint(index, count).w;
}

#else

// Returns a point of a disc with a radius of 1. All of them are at about the same distance of each other.
float2 GetPoint(int index, int count) {
  float sine, cosine;
  sincos(index * 2.3999632, sine, cosine);
  return sqrt((index + 0.5) / count) * float2(cosine, sine);
}

float GetDistance(int index, int count, float2 offset, float scale) {
  return length(offset);
}

float GetPointWeight(int index, int count) {
  return 1;
}

#endif

float3 GetColor(float4 layer) {
  return layer.rgb / max(layer.a, 0.00001);
}

// How much a point of the farther layer reaches a place. What is sharp reaches nothing.
float GetWeight(float radius, float distance) {
  return saturate(radius) * saturate(radius - distance + 0.5);
}

// Each place takes the points as far as its own radius, but none that does not reach it.
float4 BlurFarther(Texture2D<float4> layer, SamplerState state, float2 uv, float2 size, float4 here, float scale,
                   int count) {
  float greatest = GREATEST_RADIUS * size.y;
  float radius = here.a * greatest;
  if (radius < 0.25) { return here; }

  float4 color = float4(GetColor(here), 1);
  for (int index = 0; index < count; index++) {
    float2 offset = GetPoint(index, count) * radius * scale;
    float4 found = layer.SampleLevel(state, uv + offset / size, 0);
    color += float4(GetColor(found), 1) *
             (GetWeight(found.a * greatest, GetDistance(index, count, offset, radius * scale)) *
              GetPointWeight(index, count));
  }
  // From nothing at the smallest radius, or the edges would jump when the focus moves.
  return float4(lerp(GetColor(here), color.rgb / color.a, saturate(radius * 4 - 1)), 1) * here.a;
}

Layers PSDisc(Fullscreen input) {
  float2 size = GetSize(Farther);
  float greatest = GREATEST_RADIUS * size.y;
  float reach = Reach.SampleLevel(ReachSampler, input.uv, 0) * greatest;
  float4 here = Farther.SampleLevel(FartherSampler, input.uv, 0);
  Layers output;
  output.farther = BlurFarther(Farther, FartherSampler, input.uv, size, here, 1, SAMPLES);
  output.closer = 0;
  if (reach < 0.25) { return output; }

  // Each point covers what is around it, a smaller radius as much as a larger one, but in less space.
  reach = max(reach, 1);
  float own = Closer.SampleLevel(CloserSampler, input.uv, 0).a;
  float amount = GetShare(own, here.a) * GetAmount(own * greatest * 2).x;
  float2 around = float2(amount, 1); // How much of what the own radius reaches is also closer.
  float4 cover = 0;
  float4 behind = 0;
  for (int index = 0; index < SAMPLES; index++) {
    float2 offset = GetPoint(index, SAMPLES) * reach;
    float4 closer = Closer.SampleLevel(CloserSampler, input.uv + offset / size, 0);
    float4 farther = Farther.SampleLevel(FartherSampler, input.uv + offset / size, 0);
#ifdef POLYGON
    // Between a small light and what is around it, the radius is still the one of the light, and only a part of the
    // place is covered. With a smaller radius, the light would lose its corners.
    float4 near = Closer.GatherAlpha(CloserSampler, input.uv + offset / size);
    float whole = max(max(near.x, near.y), max(near.z, near.w));
    float radius = whole * greatest;
    float share = min(GetShare(closer.a, farther.a), closer.a / max(whole, 0.0001)) * GetAmount(radius * 2).x;
#else
    float radius = closer.a * greatest;
    float share = GetShare(closer.a, farther.a) * GetAmount(radius * 2).x;
#endif
    float distance = GetDistance(index, SAMPLES, offset, reach);
    float limit = max(radius, 1);
    float weight = share * saturate(limit - distance + 0.5) * reach * reach / (limit * limit);
    weight *= GetPointWeight(index, SAMPLES);
    cover += float4(GetColor(closer), 1) * weight;
    around += float2(share, 1) * (saturate(own * greatest - distance + 0.5) * GetPointWeight(index, SAMPLES));
    behind += farther / pow(1 + distance * distance, 2);
  }
  // The first is how much covers the place, and the second leaves no holes in what is closer when few points are found.
  amount = saturate(max(cover.a / SAMPLES, min(amount, around.x / around.y)));
  output.closer = float4(cover.rgb / max(cover.a, 0.0001), 1) * amount;
  // Nobody knows what something closer hides, so it is taken from what is around, mostly from what is next to it.
  float missing = saturate(1 - here.a / SHARP);
  if (behind.a > 0) { output.farther += float4(behind.rgb / behind.a, 1) * SHARP * missing; }
  return output;
}

// Hides the space between the points of the disc.
Layers PSFill(Fullscreen input) {
  static const int COUNT = 8;
  float2 size = GetSize(Farther);
  float scale = 1.5 / sqrt((float)SAMPLES);
  Layers output;
  float4 here = Farther.SampleLevel(FartherSampler, input.uv, 0);
  output.farther = BlurFarther(Farther, FartherSampler, input.uv, size, here, scale, COUNT);
  output.closer = Closer.SampleLevel(CloserSampler, input.uv, 0);
  float reach = Reach.SampleLevel(ReachSampler, input.uv, 0) * GREATEST_RADIUS * size.y;
  if (reach < 0.25) { return output; }

  for (int index = 0; index < COUNT; index++) {
    float2 offset = GetPoint(index, COUNT) * reach * scale;
    output.closer += Closer.SampleLevel(CloserSampler, input.uv + offset / size, 0);
  }
  output.closer /= COUNT + 1;
  return output;
}

// What is opaque in a pixel: the sharp image and the farther layer behind, and the closer layer in front.
struct Opaque {
  float4 closer;
  float3 behind;
  float3 farther;
  float left; // How much of what is behind is seen. The farther layer is seen in what is still missing.
};

Opaque FindOpaque(Fullscreen input) {
  int2 size = (int2)GetSize(Scene);
  int2 place = (int2)input.position.xy;
  float3 sharp = Scene.Load(int3(place, 0)).rgb;
  float2 here = Blur.Load(int3(place, 0));
  float2 least = here;
  float2 most = here;
  int2 farthest = place;
  int2 behind = place;
  for (int index = 0; index < 9; index++) {
    int2 next = clamp(place + int2(index % 3, index / 3) - 1, 0, size - 1);
    float2 radius = Blur.Load(int3(next, 0));
    if (radius.x < least.x) { behind = next; }
    if (radius.y > most.y) { farthest = next; }
    least = min(least, radius);
    most = max(most, radius);
  }

  // A pixel at the edge of something closer has a part of it, which only the blurred layer shows.
  float greatest = GREATEST_RADIUS * size.y;
  sharp = lerp(sharp, Scene.Load(int3(behind, 0)).rgb, FindEdge(least.x, most.x, size.y));

  // A pixel at the edge of something sharp has a part of the background, which is the only one that changes. The pixel
  // next to it says which color that part has.
  float4 found = FartherBlur.SampleLevel(FartherBlurSampler, input.uv, 0);
  float3 farther = found.a > 0.0001 ? GetColor(found) : sharp;
  float2 amounts = GetAmount(float2(least.y, most.y) * greatest);
  float share = most.y > least.y ? (here.y - least.y) / (most.y - least.y) : 1;
  float3 color = lerp(sharp, farther, amounts.x);
  color += (farther - Scene.Load(int3(farthest, 0)).rgb) * (share * (amounts.y - amounts.x));

  // Where something closer is, what is seen around it takes the place of its sharp image.
  Opaque output;
  output.closer = CloserBlur.SampleLevel(CloserBlurSampler, input.uv, 0);
  output.behind = max(color, 0);
  output.farther = farther;
  output.left = min(1 - output.closer.a, 1 - GetShare(here.x, here.y) * GetAmount(here.x * greatest).x);
  return output;
}

float4 PSFocus(Fullscreen input) : SV_Target0 {
  Opaque found = FindOpaque(input);
  return float4(found.closer.rgb + found.behind * found.left + found.farther * (1 - found.closer.a - found.left), 1);
}
