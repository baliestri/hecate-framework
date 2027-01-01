// Returns how much of a point light reaches a distance, which is nothing from its radius on.
float GetAttenuation(float distance, float radius) {
  float falloff = saturate(1 - pow(distance / radius, 4));
  return falloff * falloff / (1 + distance * distance);
}
