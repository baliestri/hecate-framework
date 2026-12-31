// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Hd2d;

/// <summary>
///   A side of a character that was drawn, in the order of the rows of its sheet. All of them look to the right.
/// </summary>
public enum View {
  /// <summary>Looks at the camera.</summary>
  Front,

  /// <summary>Looks at the camera and to the right.</summary>
  FrontSide,

  /// <summary>Looks to the right.</summary>
  Side,

  /// <summary>Looks away from the camera and to the right.</summary>
  BackSide,

  /// <summary>Looks away from the camera.</summary>
  Back
}
