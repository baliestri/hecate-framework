// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Lighting;

/// <summary>A way of lighting shapes, which are the same in all but the last one.</summary>
public enum LightPreset {
  /// <summary>The sun alone, going around the shapes.</summary>
  Day,

  /// <summary>A low sun and three lamps.</summary>
  Dusk,

  /// <summary>No sun, and as many lamps as a frame accepts.</summary>
  Night,

  /// <summary>The sun over a ground much larger than the screen.</summary>
  Wide
}
