// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Graphics;

/// <summary>How Card.hlsl lights a card. The numbers are the ones of the shader.</summary>
internal enum CardLight {
  /// <summary>The color already has the light.</summary>
  None = 0,

  /// <summary>The scene, for a card that turns with the camera and has no direction that lasts.</summary>
  Turning = 1,

  /// <summary>The scene, for a card with a direction of its own, such as a mesh.</summary>
  Surface = 2
}
