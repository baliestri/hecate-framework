// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Images;

/// <summary>Meshes of the file of the models, by their names there.</summary>
public enum Model {
  /// <summary>Walls and a roof, each one with its part of the same image.</summary>
  House,

  /// <summary>Two faces, whose image has holes.</summary>
  Fence,

  /// <summary>The house, with the linear filter.</summary>
  SmoothHouse,

  /// <summary>The fence, with the linear filter.</summary>
  SmoothFence
}
