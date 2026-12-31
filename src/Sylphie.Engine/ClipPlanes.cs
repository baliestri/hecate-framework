// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Engine;

/// <summary>Distances between which a camera shows things, in meters, in the direction that it looks.</summary>
/// <param name="Near">The closest one, above zero.</param>
/// <param name="Far">The farthest one, above the closest.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct ClipPlanes(float Near, float Far) {
  /// <summary>Whether a distance is between them, with both included.</summary>
  public bool Contains(float depth)
    => depth >= Near && depth <= Far;
}
