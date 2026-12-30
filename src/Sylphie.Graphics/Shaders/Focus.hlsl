// What the scene writes when the image has depth of field: its color, and how much each pixel is blurred.
struct FocusedColor {
  float4 color : SV_Target0;
  float4 blur : SV_Target1; // x: closer than the focus, y: farther
};

// Returns the radius of the blur of a point, where 1 is the greatest one: in X when it is closer than the focus, and in Y
// when it is farther. One value with a sign would vanish where the two sides are mixed.
// plane: gives the meters from the focus to a point of the world, in the direction that the camera looks
// settings: x: meters that are sharp to each side, y: how much the radius grows for each meter
float2 GetBlur(float3 world, float4 plane, float4 settings) {
  float distance = dot(float4(world, 1), plane);
  float radius = saturate(max(abs(distance) - settings.x, 0) * settings.y);
  return distance < 0 ? float2(radius, 0) : float2(0, radius);
}

// What the transparent things write over it. Their blur starts from nothing, so it does not mix with the one behind them.
struct LayeredColor {
  float4 color : SV_Target0;
  float4 blur : SV_Target1; // xy: the same, multiplied by the weight, z: weight, which is how much the blur counts
};

// Adds the blur to the color of something opaque.
FocusedColor AddBlur(float4 color, float2 blur) {
  FocusedColor output;
  output.color = color;
  output.blur = float4(blur, 0, 1);
  return output;
}

// Adds the blur to a color that is already multiplied by its opacity. What only adds its color has no alpha, so it counts
// as much as it shines.
LayeredColor AddLayer(float4 color, float2 blur) {
  float weight = saturate(max(color.a, max(color.r, max(color.g, color.b))));
  LayeredColor output;
  output.color = color;
  output.blur = float4(float3(blur, 1) * weight, weight);
  return output;
}
