// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>
///   What to draw in a frame: the opaque instances of each mesh, then what is transparent, and then what only casts
///   shadows.
/// </summary>
/// <param name="getBounds">Returns the box around a mesh.</param>
internal sealed class DrawList(Func<MeshId, Bounds> getBounds) {
  private readonly List<InstanceRange> _casters = [];
  private readonly List<(MeshId Mesh, MeshInstance Instance)> _found = [];
  private readonly List<InstanceRange> _opaque = [];
  private readonly DepthOrder _order = new();
  private readonly List<InstanceRange> _runs = [];
  private readonly List<int> _shown = [];
  private readonly SolidCards _solid = new();
  private readonly List<TransparentRange> _transparent = [];
  private int _transparentStart;

  /// <summary>Opaque instances, with one range for each mesh.</summary>
  internal ReadOnlySpan<InstanceRange> Opaque => CollectionsMarshal.AsSpan(_opaque);

  /// <summary>
  ///   Transparent instances one by one, and billboards in groups that share an image, from the farthest to the closest.
  ///   The groups only have neighbors, so they never change the order.
  /// </summary>
  internal ReadOnlySpan<TransparentRange> Transparent => CollectionsMarshal.AsSpan(_transparent);

  /// <summary>Only the instances of <see cref="Transparent" />, with neighbors of the same mesh together.</summary>
  internal ReadOnlySpan<InstanceRange> TransparentRuns => CollectionsMarshal.AsSpan(_runs);

  /// <summary>Instances that only cast shadows, with one range for each mesh.</summary>
  internal ReadOnlySpan<InstanceRange> Casters => CollectionsMarshal.AsSpan(_casters);

  /// <summary>Number of billboards to draw that are not cards.</summary>
  internal int BillboardCount { get; private set; }

  /// <summary>Cards that hide what is behind them, with one range for each image.</summary>
  internal ReadOnlySpan<CardRange> SolidCards => _solid.Ranges;

  /// <summary>Number of cards to draw: first the solid ones, and then the transparent ones.</summary>
  internal int CardCount { get; private set; }

  /// <summary>Box around the cards that cast or receive a shadow, which does not depend on the camera.</summary>
  internal Bounds CardBounds { get; private set; }

  /// <summary>Whether a card to draw has a mask, which the occlusion reads.</summary>
  internal bool HasMasks { get; private set; }

  /// <summary>
  ///   Whether something transparent is in the depth that the occlusion reads, which has only a part of its pixels.
  /// </summary>
  internal bool HasThin { get; private set; }

  /// <summary>Whether a card to draw casts a shadow.</summary>
  internal bool HasCardShadows { get; private set; }

  /// <summary>Number of instances to draw.</summary>
  internal int Count { get; private set; }

  /// <summary>
  ///   Separates the instances of a frame by the opacity, which is the W of the tint, and orders what is transparent.
  /// </summary>
  internal void Build(RenderFrame frame) {
    _casters.Clear();
    _found.Clear();
    _opaque.Clear();
    _order.Clear();
    _runs.Clear();
    _shown.Clear();
    _solid.Clear();
    _transparent.Clear();
    BillboardCount = CardCount = Count = 0;
    CardBounds = Bounds.Empty;
    HasMasks = HasCardShadows = HasThin = false;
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

    _transparentStart = Count;
    FindBillboards(frame);
    _order.Sort();
    foreach (ref readonly var item in _order.Items)
      if (item.Index < _found.Count) { AddTransparent(_found[item.Index].Mesh); }
      else {
        ref readonly var billboard = ref frame.Billboards[_shown[item.Index - _found.Count]];
        AddBillboard(billboard.Image, billboard.IsCard);
      }

    foreach (var mesh in frame.Casters.MeshSpan) {
      var count = frame.Casters[mesh].Length;
      _casters.Add(new InstanceRange(mesh, (uint)Count, (uint)count));
      Count += count;
    }
  }

  /// <summary>Copies the instances to draw to the places that the ranges say.</summary>
  internal void CopyTo(RenderFrame frame, Span<MeshInstance> target) {
    foreach (var range in _opaque) {
      var instances = frame.GetInstances(range.Mesh);
      var place = target.Slice((int)range.First, (int)range.Count);
      if (instances.Length == place.Length) { instances.CopyTo(place); }
      else { CopyOpaque(instances, place); }
    }

    foreach (var range in _casters) frame.Casters[range.Mesh].CopyTo(target[(int)range.First..]);

    var next = _transparentStart;
    foreach (ref readonly var item in _order.Items)
      if (item.Index < _found.Count) { target[next++] = _found[item.Index].Instance; }
  }

  /// <summary>Copies the billboards that are not cards to the places that the ranges say.</summary>
  internal void CopyBillboards(RenderFrame frame, Span<BillboardData> target) {
    var billboards = frame.Billboards;
    var ambient = BillboardData.GetAmbient(frame);
    var next = 0;
    foreach (ref readonly var item in _order.Items)
      if (item.Index >= _found.Count) {
        ref readonly var billboard = ref billboards[_shown[item.Index - _found.Count]];
        if (!billboard.IsCard) { target[next++] = BillboardData.Create(billboard, ambient); }
      }
  }

  /// <summary>Copies the cards to draw to the places that the ranges say.</summary>
  internal void CopyCards(RenderFrame frame, in CardView view, Span<CardData> target) {
    var billboards = frame.Billboards;
    _solid.CopyTo(billboards, view, target);
    var next = _solid.Count;
    foreach (ref readonly var item in _order.Items)
      if (item.Index >= _found.Count) {
        ref readonly var billboard = ref billboards[_shown[item.Index - _found.Count]];
        if (billboard.IsCard) { target[next++] = CardData.Create(billboard, view); }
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
    HasThin = true;
    _transparent.Add(new TransparentRange(mesh, null, first, 1));
    if (_runs.Count > 0 &&
        _runs[^1].Mesh == mesh) { _runs[^1] = _runs[^1] with { Count = _runs[^1].Count + 1 }; }
    else { _runs.Add(new InstanceRange(mesh, first, 1)); }
  }

  private void FindBillboards(RenderFrame frame) {
    var billboards = frame.Billboards;
    var standing = CardAxes.Stand(CardAxes.OfScreen(frame.View));
    for (var index = 0; index < billboards.Length; index++) {
      ref readonly var billboard = ref billboards[index];
      if (billboard.IsCard) {
        AddCard(billboard, index, standing, frame.View);
        continue;
      }

      if (!billboard.IsVisible) { continue; }

      _shown.Add(index);
      _order.Add(GetDistance(billboard.Position, frame.View));
    }

    _solid.Close();
    CardCount = _solid.Count;
  }

  private void AddCard(in Billboard billboard, int index, in CardAxes standing, in Matrix4x4 view) {
    // One that vanished still counts, as an instance does, so that the other shadows stay as they are.
    if (billboard.CastsShadow ||
        billboard.Lighting is BillboardLighting.Full) {
      CardBounds = CardBounds.Union(CardPlane.GetBounds(billboard));
    }

    if (!billboard.IsVisible) { return; }

    HasMasks |= billboard.Cutoff > 0;
    HasThin |= billboard is { Cutoff: > 0, IsSolid: false };
    HasCardShadows |= billboard.CastsShadow;
    if (billboard.IsSolid) {
      _solid.Add(index, billboard.Image);
      return;
    }

    // What is parallel to the screen is all at the distance of the pivot, and the others go by their centers.
    var place = billboard.Facing switch {
      BillboardFacing.Upright => CardPlane.Create(billboard, standing).Center,
      BillboardFacing.Fixed => CardPlane.Create(billboard, CardAxes.Turn(billboard.Orientation)).Center,
      var _ => billboard.Position
    };
    _shown.Add(index);
    _order.Add(GetDistance(place, view));
  }

  private void AddBillboard(ImageId? image, bool isCard) {
    var first = (uint)(isCard ? CardCount++ : BillboardCount++);
    if (_transparent.Count > 0 &&
        _transparent[^1] is { Mesh: null } last &&
        last.Image == image &&
        last.IsCard == isCard) { _transparent[^1] = last with { Count = last.Count + 1 }; }
    else { _transparent.Add(new TransparentRange(null, image, first, 1, isCard)); }
  }
}
