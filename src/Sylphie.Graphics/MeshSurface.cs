// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;
using Sylphie.Assets;

namespace Sylphie.Graphics;

/// <summary>Image that a mesh shows, and what of it appears.</summary>
/// <param name="Image">Image of the renderer, or null for the colors of the vertices alone.</param>
/// <param name="Cutoff">Least alpha of the image that appears.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct MeshSurface(ImageId? Image, float Cutoff) {
  /// <summary>Whether the image can leave holes, which the shadows and the occlusion need to know.</summary>
  internal bool HasMask => Cutoff > 0;

  /// <summary>Returns the surface of a mesh that was given no image.</summary>
  /// <exception cref="ArgumentException">The mesh asks for one.</exception>
  internal static MeshSurface Create(MeshData mesh)
    => mesh.Image is null
      ? Create(mesh, (ImageId?)null)
      : throw new ArgumentException($"Mesh '{mesh.Name}' has an image, which was not given with it.", nameof(mesh));

  /// <summary>Returns the surface of a mesh that was given an image, whatever its place in a model.</summary>
  /// <exception cref="ArgumentException">The mask is not valid.</exception>
  internal static MeshSurface Create(MeshData mesh, ImageId image)
    => Create(mesh, (ImageId?)image);

  /// <summary>Returns the surface of a mesh of a model, whose images are in the order of the ones of the model.</summary>
  /// <exception cref="ArgumentException">The image is not in the list, or the mask is not valid.</exception>
  internal static MeshSurface Create(MeshData mesh, IReadOnlyList<ImageId> images) {
    if (mesh.Image is not { } place) { return Create(mesh, (ImageId?)null); }

    return place >= 0 && place < images.Count
      ? Create(mesh, images[place])
      : throw new ArgumentException($"Mesh '{mesh.Name}' has the image {place}, and there are {images.Count}.",
        nameof(images));
  }

  private static MeshSurface Create(MeshData mesh, ImageId? image) {
    if (mesh.AlphaCutoff is not { } cutoff) { return new MeshSurface(image, 0); }

    if (image is null) {
      throw new ArgumentException($"Mesh '{mesh.Name}' has a mask, but no image.", nameof(mesh));
    }

    // NaN is not above anything.
    return cutoff >= 0
      ? new MeshSurface(image, cutoff)
      : throw new ArgumentException($"The alpha cutoff of the mesh '{mesh.Name}' is {cutoff}, and it starts at 0.",
        nameof(mesh));
  }
}
