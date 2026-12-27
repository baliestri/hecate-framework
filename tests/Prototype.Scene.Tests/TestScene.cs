// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Roxy.Entities;
using Sylphie.Assets;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Prototype.Scene.Tests;

/// <summary>The model of the showcase in a world, without a renderer.</summary>
internal sealed class TestScene : IDisposable {
  public readonly static ModelData Data = ModelLoader.Load(Path.Combine(AppContext.BaseDirectory, "shapes.glb"));

  public World World { get; } =
    new RuntimeBuilder().AddModule<EngineModule>().AddModule<SceneModule>().Build().CreateWorld();

  /// <summary>Its mesh identifiers are the positions in the file.</summary>
  public ShapeModel Model { get; } =
    new(Data, [.. Enumerable.Range(0, Data.Meshes.Count).Select(index => new MeshId(index))]);

  public void Dispose()
    => World.Dispose();

  public Transform GetTransform(Entity entity) {
    using var read = World.Read();
    return read.Get<Transform>(entity);
  }

  public static ModelNode GetNode(string name)
    => Data.Nodes.Single(node => string.Equals(node.Name, name, StringComparison.Ordinal));
}
