// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Core;

/// <summary>Half line that starts at a point.</summary>
/// <param name="Origin">Where it starts.</param>
/// <param name="Direction">Where it goes.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct Ray(Vector3 Origin, Vector3 Direction) {
  /// <summary>Returns where the ray crosses a horizontal plane, or null when it never does.</summary>
  public Vector3? HitPlane(float height) {
    var distance = (height - Origin.Y) / Direction.Y;
    return float.IsFinite(distance) && distance >= 0 ? Origin + Direction * distance : null;
  }
}
