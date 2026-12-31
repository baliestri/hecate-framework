// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;

namespace Prototype.Images;

/// <summary>Reads the file that <c>Assets/Models/build_models.py</c> makes.</summary>
public static class Models {
  /// <summary>Name of the file.</summary>
  public const string FILE = "models.glb";

  /// <summary>Returns the meshes in the order of <see cref="Model" />, whatever their order in the file is.</summary>
  /// <exception cref="AssetException">The file has no such mesh.</exception>
  public static MeshData[] Sort(ModelData data) {
    ArgumentNullException.ThrowIfNull(data);
    return [
      .. Enum.GetValues<Model>().Select(model =>
        data.Meshes.FirstOrDefault(mesh => string.Equals(mesh.Name, model.ToString(), StringComparison.Ordinal)) ??
        throw new AssetException($"'{FILE}' has no mesh '{model}'."))
    ];
  }
}
