// Leaves out a part of the texels, as large as what is missing in the opacity. Each square of 5 by 5 has every threshold
// once, wherever it starts. The filter of the shadows is as large, so it finds the same amount in every position.
void ThinShadow(float2 position, float opacity) {
  uint2 place = (uint2)position;
  uint threshold = (place.x + place.y * 2) % 5 * 5 + (place.x * 2 + place.y) % 5;
  clip(opacity - (threshold + 0.5) / 25);
}

// The same for what the occlusion reads. It compares neighbor pixels, which stay together in blocks of 2 by 2.
void ThinOcclusion(float2 position, float opacity) {
  static const uint THRESHOLDS[16] = {0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5};
  uint2 place = (uint2)position / 2 % 4;
  clip(opacity - (THRESHOLDS[place.y * 4 + place.x] + 0.5) / 16);
}
