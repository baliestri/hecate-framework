// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;

namespace Prototype.Hd2d;

/// <summary>Reads the file that <c>Assets/Models/build_models.py</c> makes.</summary>
public static class Models {
  /// <summary>The file, from the directory of the program.</summary>
  public const string FILE = "Assets/Models/village.glb";

  /// <summary>Returns the meshes in the order of <see cref="Model" />, whatever their order in the file is.</summary>
  /// <exception cref="AssetException">The file has no such mesh.</exception>
  public static MeshData[] Sort(ModelData data) {
    ArgumentNullException.ThrowIfNull(data);
    return [
      .. Enum.GetNames<Model>().Select(name =>
        data.Meshes.FirstOrDefault(mesh => string.Equals(mesh.Name, name, StringComparison.Ordinal)) ??
        throw new AssetException($"'{FILE}' has no mesh '{name}'."))
    ];
  }

  /// <summary>
  ///   Returns the glass of every window. The file only marks where it goes, because a mesh of glass would hide what is
  ///   behind it.
  /// </summary>
  public static Pane[] GetPanes(ModelData data) {
    ArgumentNullException.ThrowIfNull(data);
    return [
      ..
      from node in data.Nodes
      let end = node.Name.IndexOf("Glass", StringComparison.Ordinal)
      where end > 0
      select CreatePane(Enum.Parse<Model>(node.Name.AsSpan(0, end)), node.World)
    ];
  }

  private static Pane CreatePane(Model house, Matrix4x4 world)
    => Matrix4x4.Decompose(world, out var scale, out var turn, out var place)
      ? new Pane(house, place, turn, new Vector2(scale.X, scale.Y))
      : throw new AssetException($"'{FILE}' has glass that is not flat in the {house}.");
}
