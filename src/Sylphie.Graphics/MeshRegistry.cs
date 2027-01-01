// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Graphics;

/// <summary>Gives a number to each mesh.</summary>
/// <typeparam name="T">What is kept for each mesh.</typeparam>
/// <param name="next">Number of the first mesh.</param>
internal sealed class MeshRegistry<T>(int next = 0) : ResourceRegistry<T>("mesh", next) {
  internal T this[MeshId mesh] => Get(mesh.Index);

  /// <exception cref="OverflowException">There are no more numbers.</exception>
  internal MeshId Add(T mesh)
    => new(AddItem(mesh));

  /// <summary>Forgets a mesh, and returns what was kept for it.</summary>
  /// <exception cref="ArgumentException">There is no such mesh.</exception>
  internal T Remove(MeshId mesh)
    => RemoveItem(mesh.Index);

  /// <summary>Checks that every mesh of a frame can be drawn.</summary>
  /// <exception cref="ArgumentException">One of them was removed, or never existed.</exception>
  internal void Verify(RenderFrame frame) {
    foreach (var mesh in frame.MeshSpan) VerifyItem(mesh.Index, nameof(frame));

    foreach (var mesh in frame.Casters.MeshSpan) VerifyItem(mesh.Index, nameof(frame));

    foreach (ref readonly var liquid in frame.Liquids) VerifyItem(liquid.Mesh.Index, nameof(frame));
  }
}
