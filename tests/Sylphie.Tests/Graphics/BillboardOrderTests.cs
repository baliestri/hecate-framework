// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

/// <summary>The camera is at 10 on the Z axis, so a larger Z is closer.</summary>
public sealed class BillboardOrderTests {
  private readonly static ImageId? _a = new ImageId(0);
  private readonly static ImageId? _b = new ImageId(1);

  private readonly RenderFrame _frame = new() {
    View = Matrix4x4.CreateLookAt(new Vector3(0, 0, 10), Vector3.Zero, Vector3.UnitY)
  };

  private readonly DrawList _list = new(_ => new Bounds(new Vector3(-0.5f), new Vector3(0.5f)));

  [Fact]
  public void GoesFromTheFarthestToTheClosest() {
    foreach (var z in new[] { 3f, -2, 7, 0 }) Add(z, _a);

    Assert.Equal([-2, 0, 3, 7], Build().Select(data => data.Place.Z));
  }

  [Fact]
  public void NeighborsWithTheSameImageAreOneDraw() {
    AddAll((0, _a), (1, _a), (2, _a), (4, _a), (5, _b), (6, _b), (7, _a));
    AddMesh(3);
    Build();
    Assert.Equal([
      new TransparentRange(null, _a, 0, 3), new TransparentRange(new MeshId(0), null, 0, 1),
      new TransparentRange(null, _a, 3, 1), new TransparentRange(null, _b, 4, 2), new TransparentRange(null, _a, 6, 1)
    ], _list.Transparent.ToArray());
  }

  [Fact]
  public void AColorAloneIsNotTheFirstImage() {
    AddAll((0, null), (1, _a), (2, null));
    Build();
    Assert.Equal([null, _a, null], _list.Transparent.ToArray().Select(range => range.Image));
  }

  [Fact]
  public void AddingAndCoveringShareADraw() {
    for (var index = 0; index < 10; index++)
      _frame.AddBillboard(Square(index, _a) with { IsAdditive = index % 2 == 0 });

    Build();
    Assert.Equal([new TransparentRange(null, _a, 0, 10)], _list.Transparent.ToArray());
  }

  [Fact]
  public void AtTheSameDistanceAMeshComesFirstAndThenTheOrderOfTheFrame() {
    for (var index = 0; index < 100; index++)
      _frame.AddBillboard(Square(2, _a) with { Rotation = index });

    AddMesh(2);
    var drawn = Build();
    Assert.Equal(new MeshId(0), _list.Transparent[0].Mesh);
    Assert.Equal(Enumerable.Range(0, 100).Select(index => (float)index), drawn.Select(data => data.Place.W));
  }

  [Theory]
  [InlineData(0, 1, 1)]
  [InlineData(-1, 1, 1)]
  [InlineData(float.NaN, 1, 1)]
  [InlineData(1, 0, 1)]
  [InlineData(1, 1, 0)]
  [InlineData(1, -1, 1)]
  [InlineData(1, 1, float.NaN)]
  public void LeavesOutWhatDoesNotAppear(float opacity, float width, float height) {
    _frame.AddBillboard(new Billboard(default, new Vector2(width, height), new Vector4(1, 1, 1, opacity)));
    Assert.Empty(Build());
    Assert.Empty(_list.Transparent.ToArray());
  }

  [Fact]
  public void AnOpaqueColorIsStillBlended() {
    Add(0, null);
    Assert.Single(Build());
    Assert.Empty(_list.Opaque.ToArray());
  }

  /// <summary>Only meshes write to the shadow map and to the depth that the occlusion reads.</summary>
  [Fact]
  public void StaysOutOfTheRunsOfMeshes() {
    AddMesh(0);
    Add(1, _a);
    AddMesh(2);
    Build();
    Assert.Equal([new InstanceRange(new MeshId(0), 0, 2)], _list.TransparentRuns.ToArray());
    Assert.Equal(2, _list.Count);
  }

  [Fact]
  public void UsesTheAmbientOfTheFrame() {
    _frame.AmbientSky = _frame.AmbientGround = new Vector3(0.25f);
    _frame.AddBillboard(Square(0, null) with { Lighting = BillboardLighting.Ambient });
    Assert.Equal(new Vector4(0.25f, 0.25f, 0.25f, 1), Build()[0].Color);
  }

  [Fact]
  public void TenThousandOfOneImageAreOneDraw() {
    var random = new Random(1);
    for (var index = 0; index < 10_000; index++) Add(random.NextSingle() * 8, _a);

    Build();
    Assert.Equal([new TransparentRange(null, _a, 0, 10_000)], _list.Transparent.ToArray());
  }

  [Fact]
  public void FollowsTheFourViewsOfTheCamera() {
    var camera = new OrbitCamera();
    var random = new Random(3);
    for (var index = 0; index < 50; index++) {
      var place = new Vector3(random.NextSingle(), random.NextSingle(), random.NextSingle()) * 9;
      if (index % 2 == 0) { _frame.AddBillboard(Square(0, _a) with { Position = place }); }
      else {
        _frame.AddInstance(new MeshId(index % 3),
          new MeshInstance(Matrix4x4.CreateTranslation(place), new Vector4(1, 1, 1, 0.5f)));
      }
    }

    for (var turn = 0; turn < 4; turn++) {
      _frame.View = camera.View;
      var billboards = Build();
      var instances = new MeshInstance[_list.Count];
      _list.CopyTo(_frame, instances);
      var distances = new List<float>();
      foreach (var range in _list.Transparent)
        for (var index = range.First; index < range.First + range.Count; index++) {
          var data = billboards.ElementAtOrDefault((int)index);
          var place = range.Mesh is null
            ? new Vector3(data.Place.X, data.Place.Y, data.Place.Z)
            : instances[index].World.Translation;
          distances.Add(-Vector3.Transform(place, camera.View).Z);
        }

      Assert.Equal(50, distances.Count);
      for (var index = 1; index < distances.Count; index++)
        Assert.True(distances[index] <= distances[index - 1] + 0.0001f);

      camera.Turn(1);
      camera.Update(10);
    }
  }

  [Fact]
  public void TakesNoMemoryAfterTheFirstFrames() {
    var data = new BillboardData[10_000];
    var instances = new MeshInstance[10_000];
    Prepare();
    Prepare();
    var taken = long.MaxValue;
    // Another test can add the rest of the buffer of the thread to one measurement, so the least of a few counts.
    for (var turn = 0; turn < 5; turn++) {
      var before = GC.GetAllocatedBytesForCurrentThread();
      Prepare();
      taken = Math.Min(taken, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    Assert.Equal(0, taken);

    void Prepare() {
      _frame.Clear();
      for (var index = 0; index < 10_000; index++)
        if (index % 4 == 0) { AddMesh(index * 7919 % 1000, index % 40); }
        else { Add(index * 7919 % 1000, index % 3 == 0 ? _a : _b); }

      _list.Build(_frame);
      _list.CopyTo(_frame, instances);
      _list.CopyBillboards(_frame, data);
    }
  }

  private static Billboard Square(float z, ImageId? image)
    => new(new Vector3(0, 0, z), Vector2.One, Vector4.One) { Image = image };

  private void Add(float z, ImageId? image)
    => _frame.AddBillboard(Square(z, image));

  private void AddAll(params ReadOnlySpan<(float Z, ImageId? Image)> billboards) {
    foreach (var (z, image) in billboards) Add(z, image);
  }

  private void AddMesh(float z, int mesh = 0)
    => _frame.AddInstance(new MeshId(mesh),
      new MeshInstance(Matrix4x4.CreateTranslation(0, 0, z), new Vector4(1, 1, 1, 0.5f)));

  private BillboardData[] Build() {
    _list.Build(_frame);
    var drawn = new BillboardData[_list.BillboardCount];
    _list.CopyBillboards(_frame, drawn);
    return drawn;
  }
}
