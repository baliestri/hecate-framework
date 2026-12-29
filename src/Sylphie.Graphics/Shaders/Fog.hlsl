// Returns how much of the color of a point is still seen through the fog, from zero to one.
// fog: rgb: linear color, a: density for each meter
// plane: gives the meters from the start of the fog to a point of the world, in the direction that the camera looks
float GetTransmittance(float3 world, float4 fog, float4 plane) {
  return exp(-fog.a * max(dot(float4(world, 1), plane), 0));
}

// Covers a color that is already multiplied by its opacity, which stays the same. The alpha is how much the color hides
// of what is behind it, so what only adds up gets weaker without bringing the color of the fog again.
float4 AddFog(float4 color, float3 fog, float transmittance) {
  return float4(color.rgb * transmittance + fog * (1 - transmittance) * color.a, color.a);
}
