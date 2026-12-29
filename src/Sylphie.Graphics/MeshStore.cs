// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;
using Sylphie.Assets;

namespace Sylphie.Graphics;

/// <summary>Keeps the buffers of every mesh sent to the GPU.</summary>
internal sealed unsafe class MeshStore(GpuDevice device) : IDisposable {
  private readonly MeshRegistry<GpuMesh> _meshes = new();
  private readonly HashSet<MeshUpload> _uploads = [];

  internal GpuMesh this[MeshId mesh] => _meshes[mesh];

  public void Dispose() {
    foreach (var upload in _uploads.ToArray()) upload.Dispose();

    foreach (var mesh in _meshes.Values) Release(mesh);

    _meshes.Clear();
  }

  /// <summary>Returns a box around every instance of a frame.</summary>
  internal Bounds GetBounds(RenderFrame frame) {
    var result = Bounds.Empty;
    foreach (var mesh in frame.MeshSpan) {
      var bounds = _meshes[mesh].Bounds;
      foreach (ref readonly var instance in frame.GetInstances(mesh))
        result = result.Union(bounds.Transform(instance.World));
    }

    return result;
  }

  /// <summary>Starts to send meshes. The upload belongs to this store until it is closed.</summary>
  internal MeshUpload Begin(IEnumerable<MeshData> meshes, int bytesPerFrame) {
    MeshData[] items = [.. meshes];
    foreach (var mesh in items) {
      ArgumentNullException.ThrowIfNull(mesh, nameof(meshes));
      if (mesh.Vertices.Length == 0 ||
          mesh.Indices.Length == 0) {
        throw new ArgumentException($"Mesh '{mesh.Name}' is empty.", nameof(meshes));
      }
    }

    var upload = new MeshUpload(device, this, items, bytesPerFrame);
    _uploads.Add(upload);
    return upload;
  }

  internal void Close(MeshUpload upload)
    => _uploads.Remove(upload);

  internal MeshId Add(in GpuMesh mesh)
    => _meshes.Add(mesh);

  /// <summary>Releases a mesh. SDL waits for the frames that still use its buffers.</summary>
  internal void Remove(MeshId mesh)
    => Release(_meshes.Remove(mesh));

  internal void Verify(RenderFrame frame)
    => _meshes.Verify(frame);

  internal void Release(in GpuMesh mesh) {
    Release(mesh.Vertices);
    Release(mesh.Indices);
  }

  private void Release(SDL_GPUBuffer* buffer) {
    if (buffer is not null) { SDL3.SDL_ReleaseGPUBuffer(device.Handle, buffer); }
  }
}
