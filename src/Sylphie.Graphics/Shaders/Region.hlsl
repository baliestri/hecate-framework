// Reads a part of an image. The filter reads the pixels around a point, and the ones next to the part belong to something
// else, so the point stops at the center of the last pixel. The points inside stay where they are.
// limits: xy: least uv of the part, zw: greatest
float4 ReadRegion(Texture2D<float4> image, SamplerState state, float2 uv, float4 limits) {
  float2 size;
  image.GetDimensions(size.x, size.y);
  float2 inset = 0.5 / size;
  return image.SampleLevel(state, clamp(uv, limits.xy + inset, limits.zw - inset), 0);
}
