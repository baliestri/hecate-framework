// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Graphics;

/// <summary>Gives a number to each mesh. The number of one that was removed never comes back.</summary>
/// <typeparam name="T">What is kept for each mesh.</typeparam>
/// <param name="next">Number of the first mesh.</param>
internal sealed class MeshRegistry<T>(int next = 0) {
  private readonly Dictionary<int, T> _meshes = [];
  private int _next = next;

  internal T this[MeshId mesh] => _meshes[mesh.Index];

  internal int Count => _meshes.Count;

  internal IReadOnlyCollection<T> Values => _meshes.Values;

  /// <exception cref="OverflowException">There are no more numbers.</exception>
  internal MeshId Add(T mesh) {
    var id = new MeshId(_next);
    _next = checked(_next + 1);
    _meshes.Add(id.Index, mesh);
    return id;
  }

  /// <summary>Forgets a mesh, and returns what was kept for it.</summary>
  /// <exception cref="ArgumentException">There is no such mesh.</exception>
  internal T Remove(MeshId mesh)
    => _meshes.Remove(mesh.Index, out var removed)
      ? removed
      : throw new ArgumentException($"Mesh {mesh.Index} was removed or never existed.", nameof(mesh));

  /// <summary>Checks that every mesh of a frame can be drawn.</summary>
  /// <exception cref="ArgumentException">One of them was removed, or never existed.</exception>
  internal void Verify(RenderFrame frame) {
    foreach (var mesh in frame.Meshes)
      if (!_meshes.ContainsKey(mesh.Index)) {
        throw new ArgumentException($"The frame uses mesh {mesh.Index}, which was removed or never existed.",
          nameof(frame));
      }
  }

  internal void Clear()
    => _meshes.Clear();
}
