// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Instances of a frame, together by mesh. Keeps its memory from one frame to the next.</summary>
internal sealed class InstanceGroups {
  private readonly static Comparer<MeshId> _byNumber =
    Comparer<MeshId>.Create((first, second) => first.Index.CompareTo(second.Index));

  private readonly Dictionary<int, List<MeshInstance>> _groups = [];
  private readonly List<int> _unused = [];
  private readonly List<MeshId> _used = [];

  /// <summary>Meshes with at least one instance, in a stable order.</summary>
  internal IReadOnlyList<MeshId> Meshes => _used;

  /// <summary>Same as <see cref="Meshes" />, for the renderer.</summary>
  internal ReadOnlySpan<MeshId> MeshSpan => CollectionsMarshal.AsSpan(_used);

  /// <summary>Number of meshes that take memory.</summary>
  internal int KnownMeshes => _groups.Count;

  /// <summary>Returns the instances of a mesh.</summary>
  internal ReadOnlySpan<MeshInstance> this[MeshId mesh]
    => _groups.TryGetValue(mesh.Index, out var instances) ? CollectionsMarshal.AsSpan(instances) : [];

  internal void Add(MeshId mesh, in MeshInstance instance) {
    if (!_groups.TryGetValue(mesh.Index, out var instances)) { _groups.Add(mesh.Index, instances = []); }

    if (instances.Count == 0) { _used.Insert(~_used.BinarySearch(mesh, _byNumber), mesh); }

    instances.Add(instance);
  }

  /// <summary>Removes the instances, keeping their memory. A mesh without any since the previous call is forgotten.</summary>
  internal void Clear() {
    _used.Clear();
    foreach (var (mesh, instances) in _groups) {
      if (instances.Count == 0) { _unused.Add(mesh); }

      instances.Clear();
    }

    foreach (var mesh in _unused) _groups.Remove(mesh);

    _unused.Clear();
  }
}
