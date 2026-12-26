// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;
using Roxy.Entities;
using Sylphie.Graphics;

namespace Sylphie.Engine;

[Component]
[StructLayout(LayoutKind.Sequential)]
public struct MeshRenderer : IComponent {
  public MeshId Mesh;
  public Vector4 Tint;
}
