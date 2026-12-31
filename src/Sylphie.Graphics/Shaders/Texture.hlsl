// Reads the image of a mesh, and leaves out what its mask hides. Every pass that needs the mask comes through here, so all
// of them have the same holes. Only the alpha of the image counts, and never the opacity.
// cutoff: least alpha that appears
float3 ReadTexture(Texture2D<float4> image, SamplerState state, float2 uv, float cutoff) {
  // There are no smaller versions of the image to choose from.
  float4 color = image.SampleLevel(state, uv, 0);
  clip(color.a - cutoff);
  // The linear colors are multiplied by the alpha, so that the filter does not mix the ones of what is not seen.
  return color.rgb / max(color.a, 0.001);
}
