// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>What the renderer needs to know about the liquids of a frame.</summary>
/// <param name="getBounds">Returns the box around a mesh.</param>
internal sealed class LiquidList(Func<MeshId, Bounds> getBounds) {
  /// <summary>Least number that is not a rank, which is how many a set of them has.</summary>
  private const int RANKS = 64;

  /// <summary>Meters between two boxes that count as the same place. Turning one moves its sides a little.</summary>
  private const float MARGIN = 0.01f;

  /// <summary>
  ///   How much each rank moves a surface away from the camera, as a part of the depth. With less, the points of two
  ///   surfaces in the same plane mix. With more, the farther one of two surfaces hides the other. A perspective has more
  ///   precision for what is close, so it needs less.
  /// </summary>
  private const float ORTHOGRAPHIC_STEP = 4e-6f;

  private const float PERSPECTIVE_STEP = 1e-6f;
  private readonly List<Bounds> _boxes = [];
  private readonly List<int> _ranks = [];

  internal int Count => _ranks.Count;

  /// <summary>Box around all of them, which receive shadows.</summary>
  internal Bounds Bounds { get; private set; }

  /// <summary>Whether something can be seen through one of them, whose shader reads the depth of what is solid.</summary>
  internal bool IsClear { get; private set; }

  /// <summary>
  ///   Whether one of them can be in front of another, or of itself, and the closest one has to be found first. A mesh
  ///   without any thickness never is in front of itself.
  /// </summary>
  internal bool CanOverlap { get; private set; }

  /// <summary>
  ///   For each liquid, the least number that no other one before it, in the same place, has. When two are in the same
  ///   plane, the one with the least is seen. It is zero for the ones that meet no other, which stay exactly where they
  ///   are, so it does not grow with the number of liquids.
  /// </summary>
  internal ReadOnlySpan<int> Ranks => CollectionsMarshal.AsSpan(_ranks);

  internal void Build(RenderFrame frame) {
    _boxes.Clear();
    _ranks.Clear();
    Bounds = Bounds.Empty;
    IsClear = false;
    CanOverlap = frame.Liquids.Length > 1;
    foreach (ref readonly var item in frame.Liquids) {
      var shape = getBounds(item.Mesh);
      var box = shape.Transform(item.World);
      _ranks.Add(FindRank(box));
      _boxes.Add(box);
      Bounds = Bounds.Union(box);
      IsClear |= item.Liquid.Clarity > 0;
      CanOverlap |= !IsFlat(shape);
    }
  }

  /// <summary>Copies the instances to draw. The W of their tints is how far the rank moves them.</summary>
  internal void CopyTo(RenderFrame frame, Span<MeshInstance> target) {
    // Only a perspective divides by the depth.
    var step = frame.Projection.M34 == 0 ? ORTHOGRAPHIC_STEP : PERSPECTIVE_STEP;
    for (var index = 0; index < _ranks.Count; index++) {
      ref readonly var item = ref frame.Liquids[index];
      target[index] = new MeshInstance(item.World, item.Liquid.Color with { W = _ranks[index] * step });
    }
  }

  /// <summary>Returns whether a mesh is in one plane, along two of its own axes.</summary>
  private static bool IsFlat(in Bounds shape) {
    var size = shape.Maximum - shape.Minimum;
    return size.X is 0 || size.Y is 0 || size.Z is 0;
  }

  private static bool Meet(in Bounds left, in Bounds right)
    => Vector3.LessThanOrEqualAll(left.Minimum, right.Maximum + new Vector3(MARGIN)) &&
       Vector3.LessThanOrEqualAll(right.Minimum, left.Maximum + new Vector3(MARGIN));

  private int FindRank(in Bounds box) {
    var used = 0ul;
    for (var index = 0; index < _boxes.Count; index++)
      if (Meet(_boxes[index], box)) { used |= 1ul << _ranks[index]; }

    return Math.Min(BitOperations.TrailingZeroCount(~used), RANKS - 1);
  }
}
