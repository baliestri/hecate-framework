// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Roxy.Entities;

namespace Sylphie.Engine;

/// <summary>Place of an entity.</summary>
[Component]
public struct Transform : IComponent {
  /// <summary>Matrix that takes points from the entity to the world.</summary>
  public Matrix4x4 World;
}
