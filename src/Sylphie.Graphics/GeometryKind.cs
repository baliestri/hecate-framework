// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Graphics;

/// <summary>What a pipeline of meshes tests and writes.</summary>
internal enum GeometryKind {
  /// <summary>Only the depth, outside the pass of the scene.</summary>
  Depth,

  /// <summary>The color and the depth of what hides everything behind it.</summary>
  Opaque,

  /// <summary>Only the depth, in the pass of the scene.</summary>
  TransparentDepth,

  /// <summary>The color, over what is behind, where the depth is the one that is already there.</summary>
  Transparent,

  /// <summary>Only the depth of a liquid, in the pass of the scene.</summary>
  LiquidDepth,

  /// <summary>The color and the depth of a liquid, over what is behind, where it is the closest one.</summary>
  Liquid
}
