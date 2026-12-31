// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Hd2d;

/// <summary>What changes the image of the village, and can be turned on and off.</summary>
public enum ImageEffect {
  /// <summary>Places that something surrounds are darker.</summary>
  Occlusion,

  /// <summary>What is bright glows.</summary>
  Bloom,

  /// <summary>A color covers what is far.</summary>
  Fog,

  /// <summary>The air shows the light that crosses it.</summary>
  Air,

  /// <summary>Only what is near the character is sharp.</summary>
  Focus,

  /// <summary>The colors have the mood of the day or of the night.</summary>
  Colors
}
