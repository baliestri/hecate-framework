// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;

namespace Sylphie.Animation;

/// <summary>Hierarchy of a model's nodes. Joint indices match the node indices of the model.</summary>
public sealed class Skeleton {
  private readonly int[] _order;
  private readonly int?[] _parents;
  private readonly JointPose[] _rest;

  /// <summary>Uses every node of a model as a joint.</summary>
  /// <exception cref="AssetException">A node has a scale.</exception>
  public Skeleton(IReadOnlyList<ModelNode> nodes) {
    ArgumentNullException.ThrowIfNull(nodes);
    _parents = [.. nodes.Select(node => node.Parent)];
    _rest = [.. nodes.Select(ReadRest)];
    // Files may list children before their parents.
    _order = [.. Enumerable.Range(0, nodes.Count).OrderBy(GetDepth)];
  }

  /// <summary>Number of joints.</summary>
  public int Count => _rest.Length;

  /// <summary>Poses of the file, before any animation.</summary>
  public ReadOnlySpan<JointPose> Rest => _rest;

  /// <summary>Converts poses relative to each parent into matrices relative to the model.</summary>
  public void GetModelMatrices(ReadOnlySpan<JointPose> poses, Span<Matrix4x4> matrices) {
    foreach (var joint in _order) {
      var local = poses[joint].ToMatrix();
      matrices[joint] = _parents[joint] is { } parent ? local * matrices[parent] : local;
    }
  }

  private int GetDepth(int joint) {
    var depth = 0;
    for (var parent = _parents[joint]; parent is { } index; parent = _parents[index]) depth++;

    return depth;
  }

  private static JointPose ReadRest(ModelNode node)
    => Matrix4x4.Decompose(node.Local, out var scale, out var rotation, out var translation) &&
       Vector3.Distance(scale, Vector3.One) < 0.001f
      ? new JointPose(translation, rotation)
      : throw new AssetException($"Node '{node.Name}' has a scale, which animated models do not support.");
}
