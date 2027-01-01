// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class LiquidListTests {
  private readonly static Matrix4x4 _orthographic = new OrbitCamera().GetProjection(1);
  private readonly static Matrix4x4 _perspective = new PerspectiveCamera().GetProjection(1);
  private readonly RenderFrame _frame = new() { Projection = _orthographic };

  // A flat square of two meters.
  private readonly LiquidList _list = new(_ => new Bounds(new Vector3(-1, 0, -1), new Vector3(1, 0, 1)));

  [Fact]
  public void AFrameWithoutLiquidsHasNothing() {
    _list.Build(_frame);
    Assert.Equal(0, _list.Count);
    Assert.True(_list.Bounds.IsEmpty);
    Assert.False(_list.IsClear);
    Assert.Empty(_list.Ranks.ToArray());
  }

  [Fact]
  public void TheBoundsHaveAllOfThem() {
    Add(-3, 0.5f, 0);
    Add(4, -1, 2);
    _list.Build(_frame);
    Assert.Equal(new Bounds(new Vector3(-4, -1, -1), new Vector3(5, 0.5f, 3)), _list.Bounds);
  }

  /// <summary>What hides everything does not need to know what is behind it.</summary>
  [Fact]
  public void OnlyAClearOneNeedsTheDepthBehindIt() {
    Add(0, 0, 0);
    _list.Build(_frame);
    Assert.False(_list.IsClear);
    Add(9, 0, 0, 0.5f);
    Add(18, 0, 0);
    _list.Build(_frame);
    Assert.True(_list.IsClear);
  }

  [Fact]
  public void OneAloneStaysWhereItIs() {
    Add(0, 0, 0);
    Assert.Equal([0], FindRanks());
    Assert.Equal(0, Copy()[0].Tint.W);
  }

  [Fact]
  public void TwoInTheSamePlaceAreApart() {
    Add(0, 0, 0);
    Add(1, 0, 1);
    Assert.Equal([0, 1], FindRanks());
  }

  /// <summary>As the parts of a river, or puddles over a whole place.</summary>
  [Fact]
  public void AChainNeedsOnlyTwo() {
    for (var index = 0; index < 100; index++) Add(index * 1.5f, 0, 0);

    Assert.Equal(Enumerable.Range(0, 100).Select(index => index % 2), FindRanks());
  }

  [Fact]
  public void OnesThatDoNotMeetStayWhereTheyAre() {
    for (var index = 0; index < 100; index++) Add(index * 3, 0, 0);

    Assert.Equal(new int[100], FindRanks());
  }

  [Fact]
  public void ThreeThatMeetAreAllApart() {
    Add(0, 0, 0);
    Add(1, 0, 0);
    Add(0.5f, 0, 1);
    Assert.Equal([0, 1, 2], FindRanks());
  }

  /// <summary>As a pond, whose depth would only cost time.</summary>
  [Fact]
  public void OneThatIsFlatCannotOverlap() {
    Assert.False(CanOverlap());
    _frame.AddLiquid(new MeshId(0), Matrix4x4.CreateRotationZ(0.5f), new Liquid(Vector4.One));
    Assert.False(CanOverlap());
  }

  [Fact]
  public void MoreThanOneCanOverlap() {
    Add(0, 0, 0);
    Add(9, 0, 0);
    Assert.True(CanOverlap());
  }

  /// <summary>The fall of a river is in front of the rest of it, which is the same mesh.</summary>
  [Fact]
  public void OneThatIsNotFlatCanOverlapItself() {
    var list = new LiquidList(_ => new Bounds(Vector3.Zero, new Vector3(2, 0.5f, 8)));
    Add(0, 0, 0);
    list.Build(_frame);
    Assert.True(list.CanOverlap);
    _frame.Clear();
    list.Build(_frame);
    Assert.False(list.CanOverlap);
  }

  /// <summary>The number of one that ended is free again.</summary>
  [Fact]
  public void EachOneTakesTheLeastThatIsFree() {
    Add(0, 0, 0);
    Add(1.5f, 0, 0);
    Add(3, 0, 0);
    Add(1.5f, 0, 1);
    Assert.Equal([0, 1, 0, 2], FindRanks());
  }

  /// <summary>Two neighbors share an edge, and a turn can take it a little to any side.</summary>
  [Fact]
  public void OnesThatOnlyTouchAreApart() {
    Add(0, 0, 0);
    Add(2, 0, 0);
    Add(4.001f, 0, 0);
    Assert.Equal([0, 1, 0], FindRanks());
  }

  /// <summary>One over the other never needs it, because one of them is always closer.</summary>
  [Fact]
  public void OnesAtOtherHeightsStayWhereTheyAre() {
    Add(0, 0, 0);
    Add(0, 0.5f, 0);
    Assert.Equal([0, 0], FindRanks());
  }

  [Fact]
  public void ThereIsAGreatestRank() {
    for (var index = 0; index < 80; index++) Add(0, 0, 0);

    var ranks = FindRanks();
    Assert.Equal(Enumerable.Range(0, 64), ranks.Take(64));
    Assert.All(ranks.Skip(64), rank => Assert.Equal(63, rank));
  }

  /// <summary>
  ///   Larger ones change which surface is closer, and smaller ones leave points of both in the same place. They were
  ///   measured with the cameras of the engine.
  /// </summary>
  [Theory]
  [InlineData(false, 4e-6f)]
  [InlineData(true, 1e-6f)]
  public void ARankIsASmallPartOfTheDepth(bool hasPerspective, float step) {
    _frame.Projection = hasPerspective ? _perspective : _orthographic;
    for (var index = 0; index < 3; index++) Add(0, 0, 0);

    Assert.Equal([0, step, 2 * step], Copy().Select(instance => instance.Tint.W));
  }

  [Fact]
  public void CopiesThePlaceAndTheColor() {
    _frame.AddLiquid(new MeshId(3), Matrix4x4.CreateTranslation(1, 2, 3), new Liquid(new Vector4(0.1f, 0.2f, 0.3f, 1)));
    Assert.Equal([new MeshInstance(Matrix4x4.CreateTranslation(1, 2, 3), new Vector4(0.1f, 0.2f, 0.3f, 0))], Copy());
  }

  [Fact]
  public void ForgetsTheOnesOfTheLastFrame() {
    Add(0, 0, 0, 1);
    Add(0, 0, 0, 1);
    _list.Build(_frame);
    _frame.Clear();
    Add(9, 0, 0);
    Assert.Equal([0], FindRanks());
    Assert.Equal(1, _list.Count);
    Assert.False(_list.IsClear);
    Assert.Equal(8, _list.Bounds.Minimum.X);
  }

  [Fact]
  public void AllocatesNothing() {
    var target = new MeshInstance[50];
    for (var index = 0; index < target.Length; index++) Add(index, 0, 0, 1);

    Fill();
    Assert.Equal(50, _list.Count);
    Assert.Equal(0, Garbage.Measure(Fill));

    void Fill() {
      _list.Build(_frame);
      _list.CopyTo(_frame, target);
    }
  }

  private void Add(float x, float y, float z, float clarity = 0)
    => _frame.AddLiquid(new MeshId(0), Matrix4x4.CreateTranslation(x, y, z),
      new Liquid(Vector4.One) { Clarity = clarity });

  private int[] FindRanks() {
    _list.Build(_frame);
    return _list.Ranks.ToArray();
  }

  private bool CanOverlap() {
    _list.Build(_frame);
    return _list.CanOverlap;
  }

  private MeshInstance[] Copy() {
    _list.Build(_frame);
    var result = new MeshInstance[_frame.Liquids.Length];
    _list.CopyTo(_frame, result);
    return result;
  }
}
