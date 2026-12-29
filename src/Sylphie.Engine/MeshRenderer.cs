// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;
using Roxy.Entities;
using Sylphie.Graphics;

namespace Sylphie.Engine;

/// <summary>Makes an entity with a <see cref="Transform" /> visible.</summary>
[Component]
[StructLayout(LayoutKind.Sequential)]
public struct MeshRenderer : IComponent {
  /// <summary>Mesh to draw.</summary>
  public MeshId Mesh;

  /// <summary>
  ///   Linear color that multiplies the ones of the mesh, with the opacity in W. One keeps them, and zero, which is where
  ///   it starts, shows nothing.
  /// </summary>
  public Vector4 Tint;
}
