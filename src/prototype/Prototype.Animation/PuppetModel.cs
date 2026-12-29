// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Animation;
using Sylphie.Assets;
using Sylphie.Graphics;

namespace Prototype.Animation;

/// <summary>What every puppet shares: blocks, skeleton, and clips.</summary>
public sealed class PuppetModel {
  private const string STAND = "Stand";
  private readonly Dictionary<PuppetClip, AnimationClip> _clips;
  private readonly (int Joint, MeshId Mesh, bool IsStand)[] _parts;

  /// <summary>Prepares the content of the model file.</summary>
  /// <param name="data">Content of the file.</param>
  /// <param name="meshes">Identifiers of its meshes in the renderer, in the same order.</param>
  /// <exception cref="AssetException">The file lacks one of the clips.</exception>
  public PuppetModel(ModelData data, IReadOnlyList<MeshId> meshes) {
    ArgumentNullException.ThrowIfNull(data);
    Skeleton = new Skeleton(data.Nodes);
    _clips = Enum.GetValues<PuppetClip>().ToDictionary(clip => clip, clip => FindClip(data, $"{clip}"));
    _parts = [
      .. data.Nodes.Index().Where(node => node.Item.Mesh is not null)
        .Select(node => (node.Index, meshes[node.Item.Mesh!.Value],
          string.Equals(node.Item.Name, STAND, StringComparison.Ordinal)))
    ];
  }

  /// <summary>Joints of the puppet. Each one is a node of the file.</summary>
  public Skeleton Skeleton { get; }

  /// <summary>Returns a clip.</summary>
  public AnimationClip GetClip(PuppetClip clip)
    => _clips[clip];

  /// <summary>Adds each block to a frame, at the place of its joint.</summary>
  /// <param name="frame">Frame to add to.</param>
  /// <param name="joints">Matrix of each joint relative to the puppet.</param>
  /// <param name="place">Matrix of the puppet in the world.</param>
  /// <param name="color">Color of the stand, which tells one puppet from another.</param>
  public void Draw(RenderFrame frame, ReadOnlySpan<Matrix4x4> joints, in Matrix4x4 place, Vector4 color) {
    ArgumentNullException.ThrowIfNull(frame);
    foreach (var (joint, mesh, isStand) in _parts)
      frame.AddInstance(mesh, new MeshInstance(joints[joint] * place, isStand ? color : Vector4.One));
  }

  private static AnimationClip FindClip(ModelData data, string name)
    => data.Animations.FirstOrDefault(clip => string.Equals(clip.Name, name, StringComparison.Ordinal)) is { } found
      ? new AnimationClip(found)
      : throw new AssetException($"The model has no animation called '{name}'.");
}
