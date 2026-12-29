// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>What to draw in a frame: the opaque instances of each mesh, and then what is transparent.</summary>
/// <param name="getBounds">Returns the box around a mesh.</param>
internal sealed class DrawList(Func<MeshId, Bounds> getBounds) {
  private readonly List<(MeshId Mesh, MeshInstance Instance)> _found = [];
  private readonly List<InstanceRange> _opaque = [];
  private readonly DepthOrder _order = new();
  private readonly List<InstanceRange> _runs = [];
  private readonly List<int> _shown = [];
  private readonly List<TransparentRange> _transparent = [];

  /// <summary>Opaque instances, with one range for each mesh.</summary>
  internal ReadOnlySpan<InstanceRange> Opaque => CollectionsMarshal.AsSpan(_opaque);

  /// <summary>
  ///   Transparent instances one by one, and billboards in groups that share an image, from the farthest to the closest.
  ///   The groups only have neighbors, so they never change the order.
  /// </summary>
  internal ReadOnlySpan<TransparentRange> Transparent => CollectionsMarshal.AsSpan(_transparent);

  /// <summary>Only the instances of <see cref="Transparent" />, with neighbors of the same mesh together.</summary>
  internal ReadOnlySpan<InstanceRange> TransparentRuns => CollectionsMarshal.AsSpan(_runs);

  /// <summary>Number of billboards to draw.</summary>
  internal int BillboardCount { get; private set; }

  /// <summary>Number of instances to draw.</summary>
  internal int Count { get; private set; }

  /// <summary>
  ///   Separates the instances of a frame by the opacity, which is the W of the tint, and orders what is transparent.
  /// </summary>
  internal void Build(RenderFrame frame) {
    _found.Clear();
    _opaque.Clear();
    _order.Clear();
    _runs.Clear();
    _shown.Clear();
    _transparent.Clear();
    BillboardCount = Count = 0;
    foreach (var mesh in frame.MeshSpan) {
      var opaque = 0;
      var center = getBounds(mesh).Center;
      foreach (ref readonly var instance in frame.GetInstances(mesh))
        if (instance.Tint.W >= 1) { opaque++; }
        else if (instance.Tint.W > 0) {
          // A value that is not a number is neither, so it is not drawn.
          _found.Add((mesh, instance));
          _order.Add(GetDistance(Vector3.Transform(center, instance.World), frame.View));
        }

      if (opaque > 0) { _opaque.Add(new InstanceRange(mesh, (uint)Count, (uint)opaque)); }

      Count += opaque;
    }

    var billboards = frame.Billboards;
    for (var index = 0; index < billboards.Length; index++) {
      ref readonly var billboard = ref billboards[index];
      if (!billboard.IsVisible) { continue; }

      // It is parallel to the screen, so all of it is at the distance of the pivot.
      _shown.Add(index);
      _order.Add(GetDistance(billboard.Position, frame.View));
    }

    _order.Sort();
    foreach (ref readonly var item in _order.Items)
      if (item.Index < _found.Count) { AddTransparent(_found[item.Index].Mesh); }
      else { AddBillboard(billboards[_shown[item.Index - _found.Count]].Image); }
  }

  /// <summary>Copies the instances to draw to the places that the ranges say.</summary>
  internal void CopyTo(RenderFrame frame, Span<MeshInstance> target) {
    foreach (var range in _opaque) {
      var instances = frame.GetInstances(range.Mesh);
      var place = target.Slice((int)range.First, (int)range.Count);
      if (instances.Length == place.Length) { instances.CopyTo(place); }
      else { CopyOpaque(instances, place); }
    }

    var next = Count - _found.Count;
    foreach (ref readonly var item in _order.Items)
      if (item.Index < _found.Count) { target[next++] = _found[item.Index].Instance; }
  }

  /// <summary>Copies the billboards to draw to the places that the ranges say.</summary>
  internal void CopyBillboards(RenderFrame frame, Span<BillboardData> target) {
    var billboards = frame.Billboards;
    var ambient = BillboardData.GetAmbient(frame);
    var next = 0;
    foreach (ref readonly var item in _order.Items)
      if (item.Index >= _found.Count) {
        target[next++] = BillboardData.Create(billboards[_shown[item.Index - _found.Count]], ambient);
      }
  }

  /// <summary>Returns how far a point is, in the direction that the camera looks.</summary>
  private static float GetDistance(Vector3 point, in Matrix4x4 view)
    => -Vector3.Transform(point, view).Z;

  private static void CopyOpaque(ReadOnlySpan<MeshInstance> instances, Span<MeshInstance> target) {
    var next = 0;
    foreach (ref readonly var instance in instances)
      if (instance.Tint.W >= 1) { target[next++] = instance; }
  }

  private void AddTransparent(MeshId mesh) {
    var first = (uint)Count++;
    _transparent.Add(new TransparentRange(mesh, null, first, 1));
    if (_runs.Count > 0 &&
        _runs[^1].Mesh == mesh) { _runs[^1] = _runs[^1] with { Count = _runs[^1].Count + 1 }; }
    else { _runs.Add(new InstanceRange(mesh, first, 1)); }
  }

  private void AddBillboard(ImageId? image) {
    var first = (uint)BillboardCount++;
    if (_transparent.Count > 0 &&
        _transparent[^1] is { Mesh: null } last &&
        last.Image == image) { _transparent[^1] = last with { Count = last.Count + 1 }; }
    else { _transparent.Add(new TransparentRange(null, image, first, 1)); }
  }
}
