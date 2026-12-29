// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Roxy.Entities;
using Sylphie.Assets;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Prototype.Scene.Tests;

/// <summary>A scene of the showcase in a world, without a renderer.</summary>
internal sealed class TestScene(Landmark landmark = Landmark.Tower) : IDisposable {
  private readonly IReadOnlyList<ModelData> _files = Load(landmark);

  public World World { get; } =
    new RuntimeBuilder().AddModule<EngineModule>().AddModule<SceneModule>().Build().CreateWorld();

  /// <summary>Its mesh identifiers are the positions in the files, one after the other.</summary>
  public ShapeModel Model
    => new(_files, [.. Enumerable.Range(0, GetMeshes().Count).Select(index => new MeshId(index))]);

  public void Dispose()
    => World.Dispose();

  public Transform GetTransform(Entity entity) {
    using var read = World.Read();
    return read.Get<Transform>(entity);
  }

  public IReadOnlyList<MeshData> GetMeshes()
    => [.. _files.SelectMany(file => file.Meshes)];

  /// <summary>Returns a node, and the file where it is.</summary>
  public (ModelNode Node, ModelData File) Find(string name)
    => _files.SelectMany(file => file.Nodes, (file, node) => (node, file))
      .Single(found => string.Equals(found.node.Name, name, StringComparison.Ordinal));

  private static IReadOnlyList<ModelData> Load(Landmark landmark) {
    var files = new SceneFiles(AppContext.BaseDirectory, landmark, TimeSpan.Zero);
    files.LoadAsync(CancellationToken.None).GetAwaiter().GetResult();
    return files.Models;
  }
}
