// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

/// <summary>The camera is at 10 on the Z axis, so a larger Z is closer.</summary>
public sealed class CardOrderTests {
  private readonly static ImageId? _a = new ImageId(0);
  private readonly static ImageId? _b = new ImageId(1);

  private readonly RenderFrame _frame = new() {
    View = Matrix4x4.CreateLookAt(new Vector3(0, 0, 10), Vector3.Zero, Vector3.UnitY)
  };

  private readonly DrawList _list = new(_ => new Bounds(new Vector3(-0.5f), new Vector3(0.5f)));

  /// <summary>The depth decides what is seen, so solid ones do not need any order.</summary>
  [Fact]
  public void SolidOnesAreOneDrawForEachImage() {
    foreach (var (z, image) in new[] { (0, _a), (5, _b), (1, _a), (2, null), (3, _b), (4, _a) })
      _frame.AddBillboard(Mask(z, image));

    var drawn = Build();
    Assert.Equal([new CardRange(_a, 0, 3), new CardRange(_b, 3, 2), new CardRange(null, 5, 1)],
      _list.SolidCards.ToArray());
    Assert.Empty(_list.Transparent.ToArray());
    Assert.Equal([0, 1, 4, 5, 3, 2], drawn.Select(data => data.Corner.Z));
  }

  [Fact]
  public void OneThatVanishesTakesItsPlaceAmongWhatIsTransparent() {
    _frame.AddBillboard(Mask(2, _a, 0.99f));
    _frame.AddBillboard(Mask(1, _a, 0.5f));
    _frame.AddBillboard(Particle(3, _a));
    _frame.AddBillboard(Particle(0, _a) with { IsAdditive = true });
    _frame.AddBillboard(Mask(9, _a));
    AddMesh(1.5f);
    var drawn = Build();
    Assert.Equal([
      new TransparentRange(null, _a, 0, 1), new TransparentRange(null, _a, 1, 1, true),
      new TransparentRange(new MeshId(0), null, 0, 1), new TransparentRange(null, _a, 2, 1, true),
      new TransparentRange(null, _a, 1, 1)
    ], _list.Transparent.ToArray());
    // The solid one comes first in the buffer.
    Assert.Equal([9, 1, 2], drawn.Select(data => data.Corner.Z));
    Assert.Equal((2, 3), (_list.BillboardCount, _list.CardCount));
  }

  [Fact]
  public void OnlyNeighborsThatVanishShareADraw() {
    foreach (var (z, image) in new[] { (0, _a), (1, _a), (2, _b), (3, _a) }) _frame.AddBillboard(Mask(z, image, 0.5f));

    Build();
    Assert.Equal([
      new TransparentRange(null, _a, 0, 2, true), new TransparentRange(null, _b, 2, 1, true),
      new TransparentRange(null, _a, 3, 1, true)
    ], _list.Transparent.ToArray());
  }

  [Theory]
  [InlineData(1)]
  [InlineData(5)]
  [InlineData(float.PositiveInfinity)]
  public void AnOpacityOfOneOrMoreIsSolid(float opacity) {
    _frame.AddBillboard(Mask(0, _a, opacity));
    Build();
    Assert.Equal([new CardRange(_a, 0, 1)], _list.SolidCards.ToArray());
  }

  [Theory]
  [InlineData(0)]
  [InlineData(-1)]
  [InlineData(float.NaN)]
  public void WhatVanishedIsNotDrawn(float opacity) {
    _frame.AddBillboard(Mask(0, _a, opacity));
    Assert.Empty(Build());
  }

  /// <summary>Without a mask, even an opaque color is blended, as a particle is.</summary>
  [Fact]
  public void OneWithoutAMaskIsBlended() {
    _frame.AddBillboard(Mask(0, _a) with { Cutoff = 0, Facing = BillboardFacing.Fixed });
    _frame.AddBillboard(Mask(1, _a) with { Cutoff = 0, Lighting = BillboardLighting.Full });
    Build();
    Assert.Equal([new TransparentRange(null, _a, 0, 2, true)], _list.Transparent.ToArray());
    Assert.Empty(_list.SolidCards.ToArray());
  }

  /// <summary>What is not parallel to the screen goes by its center, which is not where its pivot is.</summary>
  [Fact]
  public void AFixedOneGoesByItsCenter() {
    // From Z 0 to Z 4, away from the pivot.
    var orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2);
    _frame.AddBillboard(new Billboard(default, new Vector2(1, 4), new Vector4(1, 1, 1, 0.5f)) {
      Facing = BillboardFacing.Fixed, Orientation = orientation, Pivot = new Vector2(0.5f, 0), Image = _a
    });
    _frame.AddBillboard(Particle(1, _b));
    _frame.AddBillboard(Particle(3, _b));
    Build();
    Assert.Equal([_b, _a, _b], _list.Transparent.ToArray().Select(range => range.Image));
  }

  /// <summary>As with meshes, a shadow that vanishes must not change the others at the end.</summary>
  [Fact]
  public void WhatVanishedStillCountsForTheAreaWithShadows() {
    _frame.AddBillboard(Mask(0, _a, 0) with { Position = new Vector3(0, 50, 0), CastsShadow = true });
    Build();
    Assert.Equal(50, _list.CardBounds.Center.Y);
  }

  [Fact]
  public void OnlyWhatCastsOrTakesAShadowCountsForItsArea() {
    _frame.AddBillboard(Particle(0, _a));
    _frame.AddBillboard(Particle(0, _a) with { Facing = BillboardFacing.Upright });
    _frame.AddBillboard(Mask(0, _a));
    Build();
    Assert.True(_list.CardBounds.IsEmpty);
    _frame.AddBillboard(Particle(0, _a) with { Lighting = BillboardLighting.Full });
    Build();
    Assert.False(_list.CardBounds.IsEmpty);
  }

  /// <summary>Without any, the pass of the shadows or the one of the occlusion skips the cards.</summary>
  [Theory]
  [InlineData(0, false, 1, false, false)]
  [InlineData(0.5f, false, 1, true, false)]
  [InlineData(0.5f, true, 1, true, true)]
  [InlineData(0.5f, true, 0.5f, true, true)]
  [InlineData(0.5f, true, 0, false, false)]
  public void KnowsWhichPassesHaveCards(float cutoff, bool castsShadow, float opacity, bool hasMasks,
    bool hasCardShadows) {
    _frame.AddBillboard(Mask(0, _a, opacity) with { Cutoff = cutoff, CastsShadow = castsShadow });
    Build();
    Assert.Equal((hasMasks, hasCardShadows), (_list.HasMasks, _list.HasCardShadows));
    _frame.Clear();
    Build();
    Assert.Equal((false, false), (_list.HasMasks, _list.HasCardShadows));
  }

  [Fact]
  public void AFrameWithoutCardsHasNothingNew() {
    AddMesh(0);
    _frame.AddBillboard(Particle(0, _a));
    Build();
    Assert.Empty(_list.SolidCards.ToArray());
    Assert.Equal(0, _list.CardCount);
    Assert.True(_list.CardBounds.IsEmpty);
  }

  [Fact]
  public void TurningTheCameraMovesOnlyWhatIsSeen() {
    var camera = new OrbitCamera();
    _frame.AddBillboard(Mask(2, _a) with { CastsShadow = true, Lighting = BillboardLighting.Full });
    _frame.View = camera.View;
    var before = Build()[0];
    var bounds = _list.CardBounds;
    camera.Turn(1);
    camera.Update(10);
    _frame.View = camera.View;
    var after = Build()[0];
    Assert.NotEqual(before.Right, after.Right);
    Assert.Equal((before.ShadowCorner, before.ShadowRight, before.ShadowUp),
      (after.ShadowCorner, after.ShadowRight, after.ShadowUp));
    Assert.Equal(bounds, _list.CardBounds);
  }

  [Fact]
  public void TakesNoMemoryAfterTheFirstFrames() {
    var data = new CardData[2_000];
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
      for (var index = 0; index < 2_000; index++)
        _frame.AddBillboard(Mask(index * 7919 % 1000, index % 3 == 0 ? _a : _b, index % 5 == 0 ? 0.5f : 1));

      _list.Build(_frame);
      _list.CopyCards(_frame, CardView.Create(_frame, 0.01f), data);
    }
  }

  private static Billboard Particle(float z, ImageId? image)
    => new(new Vector3(0, 0, z), Vector2.One, Vector4.One) { Image = image };

  /// <summary>Its corner is at the same Z.</summary>
  private static Billboard Mask(float z, ImageId? image, float opacity = 1)
    => new(new Vector3(0, 0, z), Vector2.One, new Vector4(1, 1, 1, opacity)) {
      Image = image, Facing = BillboardFacing.Upright, Cutoff = 0.5f
    };

  private void AddMesh(float z)
    => _frame.AddInstance(new MeshId(0),
      new MeshInstance(Matrix4x4.CreateTranslation(0, 0, z), new Vector4(1, 1, 1, 0.5f)));

  private CardData[] Build() {
    _list.Build(_frame);
    var drawn = new CardData[_list.CardCount];
    _list.CopyCards(_frame, CardView.Create(_frame, 0.01f), drawn);
    return drawn;
  }
}
