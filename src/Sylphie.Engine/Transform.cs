// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Roxy.Entities;

namespace Sylphie.Engine;

[Component]
public struct Transform : IComponent {
  public Matrix4x4 World;
}
