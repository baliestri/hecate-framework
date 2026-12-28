// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Roxy.Entities;
using Sylphie.Engine;

namespace Prototype.Scene;

/// <summary>Advances everything that turns.</summary>
[System]
public readonly partial struct SpinSystem : ISystem {
  /// <summary>Turns one entity.</summary>
  public void Execute(ref Transform transform, ref Spin spin, [Input] in Touch touch) {
    spin.Angle = (spin.Angle + spin.Speed * touch.Seconds) % MathF.Tau;
    transform.World = Matrix4x4.CreateRotationY(spin.Angle) * spin.Rest;
  }
}
