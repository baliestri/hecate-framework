// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Roxy.Entities;
using Sylphie.Graphics;

namespace Sylphie.Engine;

/// <summary>Copies the visible entities of a world to a render frame.</summary>
/// <param name="world">World to read, which must have the <see cref="EngineModule" />.</param>
public sealed class RenderExtractor(World world) {
  private readonly PreparedQuery _query = world.Query().Read<Transform>().Read<MeshRenderer>().Prepare();

  /// <summary>
  ///   Adds one instance for each entity with a <see cref="Transform" /> and a <see cref="MeshRenderer" />.
  /// </summary>
  public void Extract(RenderFrame frame) {
    ArgumentNullException.ThrowIfNull(frame);
    using var scope = _query.Read();
    foreach (var chunk in scope) {
      var transforms = chunk.Read<Transform>();
      var renderers = chunk.Read<MeshRenderer>();
      for (var row = 0; row < transforms.Length; row++)
        frame.AddInstance(renderers[row].Mesh, new MeshInstance(transforms[row].World, renderers[row].Tint));
    }
  }
}
