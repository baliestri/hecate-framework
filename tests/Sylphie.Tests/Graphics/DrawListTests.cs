// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class DrawListTests {
  private readonly RenderFrame _frame = new() {
    View = Matrix4x4.CreateLookAt(new Vector3(0, 0, 10), Vector3.Zero, Vector3.UnitY)
  };

  private readonly DrawList _list = new(_ => new Bounds(new Vector3(-0.5f), new Vector3(0.5f)));

  [Theory]
  [InlineData(1)]
  [InlineData(1.5f)]
  [InlineData(float.PositiveInfinity)]
  public void OneAndAboveIsOpaque(float opacity) {
    Add(0, 0, opacity);
    var drawn = Build();
    Assert.Equal([new InstanceRange(new MeshId(0), 0, 1)], _list.Opaque.ToArray());
    Assert.Empty(_list.Transparent.ToArray());
    Assert.Single(drawn);
  }

  [Theory]
  [InlineData(0)]
  [InlineData(-0.5f)]
  [InlineData(float.NegativeInfinity)]
  [InlineData(float.NaN)]
  public void ZeroAndBelowIsNotDrawn(float opacity) {
    Add(0, 0, opacity);
    Assert.Empty(Build());
    Assert.Empty(_list.Opaque.ToArray());
    Assert.Empty(_list.Transparent.ToArray());
  }

  [Theory]
  [InlineData(0.5f)]
  [InlineData(float.Epsilon)]
  [InlineData(0.99999994f)]
  public void WhatIsBetweenIsTransparent(float opacity) {
    Add(0, 0, opacity);
    Assert.Equal(opacity, Assert.Single(Build()).Tint.W);
    Assert.Empty(_list.Opaque.ToArray());
    Assert.Equal([new TransparentRange(new MeshId(0), null, 0, 1)], _list.Transparent.ToArray());
  }

  [Fact]
  public void DrawsTheTransparentOnesAfterTheOpaqueOnes() {
    Add(1, 1, 0.5f);
    Add(0, 2, 1);
    Add(0, 3, 0.5f);
    Add(0, 4, 0);
    Add(0, 5, 1);
    Add(1, 6, 1);
    Assert.Equal([2f, 5, 6, 1, 3], Build().Select(instance => instance.World.M43));
    Assert.Equal([new InstanceRange(new MeshId(0), 0, 2), new InstanceRange(new MeshId(1), 2, 1)],
      _list.Opaque.ToArray());
    Assert.Equal([new TransparentRange(new MeshId(1), null, 3, 1), new TransparentRange(new MeshId(0), null, 4, 1)],
      _list.Transparent.ToArray());
  }

  [Fact]
  public void WithoutTransparencyDrawsWhatWasAdded() {
    for (var index = 0; index < 10; index++) Add(index % 3, index, 1);

    Assert.Equal([.. _frame.Meshes.SelectMany(mesh => _frame.GetInstances(mesh).ToArray())], Build());
    Assert.Equal(3, _list.Opaque.Length);
    Assert.Empty(_list.Transparent.ToArray());
    Assert.Empty(_list.TransparentRuns.ToArray());
  }

  [Fact]
  public void EqualDistancesFollowTheMeshAndThenTheOrderOfTheFrame() {
    for (var index = 0; index < 60; index++)
      _frame.AddInstance(new MeshId(1 - index % 2),
        new MeshInstance(Matrix4x4.CreateTranslation(index, 0, 0), new Vector4(1, 1, 1, 0.5f)));

    var expected = Enumerable.Range(0, 60).OrderByDescending(index => index % 2).Select(index => (float)index)
      .ToArray();
    Assert.Equal(expected, Build().Select(instance => instance.World.M41));
    Assert.Equal(expected, Build().Select(instance => instance.World.M41));
  }

  [Fact]
  public void MeasuresTheCenterOfTheBox() {
    // The box of the second mesh is far behind its origin.
    var list = new DrawList(mesh => mesh.Index == 0
      ? new Bounds(new Vector3(-0.5f), new Vector3(0.5f))
      : new Bounds(new Vector3(-0.5f, -0.5f, -6), new Vector3(0.5f, 0.5f, -4)));
    Add(0, 0, 0.5f);
    Add(1, 2, 0.5f);
    list.Build(_frame);
    Assert.Equal([1, 0], list.Transparent.ToArray().Select(range => range.Mesh!.Value.Index));
  }

  [Fact]
  public void FollowsTheFourViewsOfTheCamera() {
    var camera = new OrbitCamera();
    var random = new Random(7);
    for (var index = 0; index < 50; index++)
      _frame.AddInstance(new MeshId(index % 4), new MeshInstance(
        Matrix4x4.CreateTranslation(random.NextSingle() * 9, random.NextSingle(), random.NextSingle() * 9),
        new Vector4(1, 1, 1, 0.5f)));

    var orders = new List<float[]>();
    for (var turn = 0; turn < 4; turn++) {
      _frame.View = camera.View;
      var distances = Build().Select(instance => -Vector3.Transform(instance.World.Translation, camera.View).Z)
        .ToArray();
      Assert.Equal(distances.OrderDescending(), distances);
      orders.Add(distances);
      camera.Turn(1);
      camera.Update(10);
    }

    Assert.Equal(4, orders.DistinctBy(order => order[0]).Count());
  }

  [Fact]
  public void JoinsNeighborsOfTheSameMesh() {
    Add(0, 1, 1);
    foreach (var (mesh, z) in new[] { (0, 2f), (0, 3f), (1, 4f), (0, 5f) }) Add(mesh, z, 0.5f);

    Build();
    Assert.Equal(4, _list.Transparent.Length);
    Assert.Equal([
      new InstanceRange(new MeshId(0), 1, 2), new InstanceRange(new MeshId(1), 3, 1),
      new InstanceRange(new MeshId(0), 4, 1)
    ], _list.TransparentRuns.ToArray());
  }

  [Fact]
  public void TakesNoMemoryForEachInstance() {
    for (var index = 0; index < 10_000; index++) Add(index % 5, index * 7919 % 1000, index % 2 == 0 ? 1 : 0.5f);

    _list.Build(_frame);
    _list.Build(_frame);
    // A collection that another test causes can add the rest of the buffer of the thread to one measurement, so the
    // least of a few is what a build takes.
    var taken = long.MaxValue;
    for (var turn = 0; turn < 5; turn++) {
      var before = GC.GetAllocatedBytesForCurrentThread();
      _list.Build(_frame);
      taken = Math.Min(taken, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    Assert.Equal(0, taken);
  }

  /// <summary>Only what is drawn with holes, for the occlusion to see a part of it, leaves them in the depth.</summary>
  [Theory]
  [InlineData(1, false)]
  [InlineData(0.5f, true)]
  [InlineData(0, false)]
  public void AnInstanceThatVanishesIsThin(float opacity, bool isThin) {
    Add(0, 0, opacity);
    _ = Build();
    Assert.Equal(isThin, _list.HasThin);
  }

  [Theory]
  [InlineData(0.5f, 1, false)]
  [InlineData(0.5f, 0.5f, true)]
  [InlineData(0, 0.5f, false)] // It has no depth at all.
  public void ABillboardWithAMaskThatVanishesIsThin(float cutoff, float opacity, bool isThin) {
    _frame.AddBillboard(new Billboard(Vector3.Zero, Vector2.One, Vector4.One with { W = opacity }) { Cutoff = cutoff });
    _ = Build();
    Assert.Equal(isThin, _list.HasThin);
    _frame.Clear();
    _ = Build();
    Assert.False(_list.HasThin);
  }

  /// <summary>They share the buffer with the others, but only the shadows find them in it.</summary>
  [Fact]
  public void WhatOnlyCastsShadowsComesAfterEverythingElse() {
    foreach (var (mesh, z) in new[] { (2, 7f), (0, 8f), (2, 9f) })
      _frame.AddCaster(new MeshId(mesh), Matrix4x4.CreateTranslation(0, 0, z));

    Add(0, 1, 1);
    Add(0, 3, 0.5f);
    Add(1, 2, 0.5f);
    _frame.AddBillboard(new Billboard(Vector3.Zero, Vector2.One, Vector4.One));
    var drawn = Build();
    Assert.Equal([1f, 2, 3, 8, 7, 9], drawn.Select(instance => instance.World.M43));
    Assert.Equal([new InstanceRange(new MeshId(0), 0, 1)], _list.Opaque.ToArray());
    Assert.Equal([new InstanceRange(new MeshId(1), 1, 1), new InstanceRange(new MeshId(0), 2, 1)],
      _list.TransparentRuns.ToArray());
    Assert.Equal([new InstanceRange(new MeshId(0), 3, 1), new InstanceRange(new MeshId(2), 4, 2)],
      _list.Casters.ToArray());
    Assert.All(drawn[3..], instance => Assert.Equal(Vector4.One, instance.Tint));
    _frame.Clear();
    Assert.Empty(Build());
    Assert.Empty(_list.Casters.ToArray());
  }

  private void Add(int mesh, float z, float opacity)
    => _frame.AddInstance(new MeshId(mesh),
      new MeshInstance(Matrix4x4.CreateTranslation(0, 0, z), new Vector4(1, 1, 1, opacity)));

  private MeshInstance[] Build() {
    _list.Build(_frame);
    var drawn = new MeshInstance[_list.Count];
    _list.CopyTo(_frame, drawn);
    return drawn;
  }
}
