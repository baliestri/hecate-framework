// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Hd2d;

/// <summary>What a particle looks like, which is a part of the drawing of the effects.</summary>
public enum EffectPart {
  /// <summary>Smoke that just left the fire.</summary>
  SmallPuff,

  /// <summary>Smoke over the fire.</summary>
  MediumPuff,

  /// <summary>Smoke far from the fire.</summary>
  LargePuff,

  /// <summary>One pixel, which takes any color.</summary>
  Ember,

  /// <summary>An ember of four pixels.</summary>
  LargeEmber,

  /// <summary>Rain that falls slower.</summary>
  ShortDrop,

  /// <summary>Rain.</summary>
  Drop,

  /// <summary>Rain that falls faster.</summary>
  LongDrop,

  /// <summary>What a drop leaves on the ground.</summary>
  Splash,

  /// <summary>A light that shines for a moment.</summary>
  Star,

  /// <summary>A smaller light.</summary>
  Cross,

  /// <summary>A ray that goes up.</summary>
  Beam
}
