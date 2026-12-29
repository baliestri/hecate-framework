// Parts of each column of the air. AirGrid.cs has the same number.
static const uint AIR_SLICES = 48;

// Where the air is, for what fills the grid and for what reads it.
struct AirPlace {
  float4 pixels; // Takes a pixel to a place of the grid: xy: product, zw: sum
  float4 height; // Height of what is seen there, at the camera: x: at the corner, yz: change along the grid, w: closest depth
  float4 slope; // Change of the height for each meter: x: at the corner, yz: change along the grid, w: farthest depth
  float4 plane; // Meters from the camera
  float4 layer; // x: top, y: bottom
};

// Returns from which depth to which one the air is, in what is seen through a place of the grid.
float2 FindAir(AirPlace air, float2 place) {
  static const float FARTHEST = 100; // Meters, for what is almost level and would never leave the air.
  float height = dot(float3(1, place), air.height.xyz);
  float slope = dot(float3(1, place), air.slope.xyz);
  slope = abs(slope) < 0.000001 ? 0.000001 : slope;
  float2 ends = (air.layer.xy - height) / slope;
  float start = max(min(ends.x, ends.y), air.height.w);
  float end = min(min(max(ends.x, ends.y), air.slope.w), start + FARTHEST);
  return float2(start, max(start, end));
}
