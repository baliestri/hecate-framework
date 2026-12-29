// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;
using Roxy.Entities;

namespace Prototype.Scene;

/// <summary>Marks a block, which rises when the pointer comes close.</summary>
[Component]
[StructLayout(LayoutKind.Auto)]
public struct Block : IComponent {
  /// <summary>Center on the ground.</summary>
  public Vector3 Place;

  /// <summary>How much it has risen, from 0 to 1.</summary>
  public float Rise;
}
