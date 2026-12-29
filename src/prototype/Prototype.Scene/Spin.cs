// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;
using Roxy.Entities;

namespace Prototype.Scene;

/// <summary>Turns an entity around its own vertical axis.</summary>
[Component]
[StructLayout(LayoutKind.Auto)]
public struct Spin : IComponent {
  /// <summary>Matrix of the entity before turning.</summary>
  public Matrix4x4 Rest;

  /// <summary>Radians per second.</summary>
  public float Speed;

  /// <summary>Current angle, in radians.</summary>
  public float Angle;
}
