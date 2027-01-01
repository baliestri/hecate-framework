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

  /// <summary>Returns a box around every instance of a frame, without the ones that only cast shadows.</summary>
  internal Bounds GetBounds(RenderFrame frame) {
    var result = Bounds.Empty;
    foreach (var mesh in frame.MeshSpan) result = result.Union(GetBounds(mesh, frame.GetInstances(mesh)));

    return result;
  }

  /// <summary>Returns a box around what only casts shadows in a frame.</summary>
  internal Bounds GetCasterBounds(RenderFrame frame) {
    var result = Bounds.Empty;
    foreach (var mesh in frame.Casters.MeshSpan) result = result.Union(GetBounds(mesh, frame.Casters[mesh]));

    return result;
  }

  /// <summary>Starts to send meshes. The upload belongs to this store until it is closed.</summary>
  /// <param name="meshes">Meshes to send.</param>
  /// <param name="getSurface">Returns what a mesh shows. It is only called now, so what it reads can change later.</param>
  /// <param name="images">Where the images of the surfaces are.</param>
  /// <param name="bytesPerFrame">Most bytes that each step sends.</param>
  internal MeshUpload Begin(IEnumerable<MeshData> meshes, Func<MeshData, MeshSurface> getSurface, ImageStore images,
    int bytesPerFrame) {
    MeshData[] items = [.. meshes];
    foreach (var mesh in items) {
      ArgumentNullException.ThrowIfNull(mesh, nameof(meshes));
      if (mesh.Vertices.Length == 0 ||
          mesh.Indices.Length == 0) {
        throw new ArgumentException($"Mesh '{mesh.Name}' is empty.", nameof(meshes));
      }
    }

    MeshSurface[] surfaces = [.. items.Select(getSurface)];
    images.Verify(surfaces, nameof(meshes));
    var upload = new MeshUpload(device, this, images, items, surfaces, bytesPerFrame);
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

  /// <summary>Checks that every mesh of a frame can be drawn, with its image.</summary>
  /// <exception cref="ArgumentException">A mesh or its image was removed, or never existed.</exception>
  internal void Verify(RenderFrame frame, ImageStore images) {
    _meshes.Verify(frame);
    foreach (var mesh in frame.MeshSpan) images.Verify([_meshes[mesh].Surface], nameof(frame));

    foreach (var mesh in frame.Casters.MeshSpan) images.Verify([_meshes[mesh].Surface], nameof(frame));

    foreach (ref readonly var liquid in frame.Liquids)
      images.Verify([_meshes[liquid.Mesh].Surface], nameof(frame));
  }

  internal void Release(in GpuMesh mesh) {
    Release(mesh.Vertices);
    Release(mesh.Indices);
  }

  private Bounds GetBounds(MeshId mesh, ReadOnlySpan<MeshInstance> instances) {
    var bounds = _meshes[mesh].Bounds;
    var result = Bounds.Empty;
    foreach (ref readonly var instance in instances) result = result.Union(bounds.Transform(instance.World));

    return result;
  }

  private void Release(SDL_GPUBuffer* buffer) {
    if (buffer is not null) { SDL3.SDL_ReleaseGPUBuffer(device.Handle, buffer); }
  }
}
