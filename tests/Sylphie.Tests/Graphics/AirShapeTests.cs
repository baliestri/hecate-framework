// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class AirShapeTests {
  public static TheoryData<int, int> Windows
    => new() {
      { 1600, 900 }, { 1920, 1080 }, { 3840, 2160 }, { 1280, 1024 }, { 641, 361 }, { 3440, 1440 }, { 5120, 1440 },
      { 400, 900 }, { 1, 1 }
    };

  /// <summary>What is prepared has to be what a frame with air asks for, or it is created again.</summary>
  [Theory]
  [MemberData(nameof(Windows))]
  public void ItHasTheSizeOfTheGridOfAFrame(int width, int height) {
    foreach (var projection in (Matrix4x4[]) [
               Orthographic(width, height), Orthographic(width, height, 3.7f), Perspective(width, height),
               Orthographic(4, 3), Matrix4x4.Identity
             ]) {
      var grid = AirGrid.Create(Matrix4x4.Identity, projection);
      var shape = AirShape.Create(projection, (uint)width, (uint)height);
      Assert.Equal((grid.Columns, grid.Rows), shape.GetSize((uint)width, (uint)height));
    }
  }

  /// <summary>A game gives the projection of the new window only when it draws, which can be much later.</summary>
  [Theory]
  [MemberData(nameof(Windows))]
  public void ItFollowsTheShapeOfTheWindow(int width, int height) {
    var shape = AirShape.Create(Orthographic(1600, 900), 1600, 900);
    var grid = AirGrid.Create(Matrix4x4.Identity, Orthographic(width, height));
    Assert.Equal((grid.Columns, grid.Rows), shape.GetSize((uint)width, (uint)height));
  }

  [Fact]
  public void AnotherSizeWithTheSameShapeKeepsTheGrid() {
    var shape = AirShape.Create(Orthographic(1600, 900), 1600, 900);
    Assert.Equal(shape.GetSize(1600, 900), shape.GetSize(3840, 2160));
    Assert.NotEqual(shape.GetSize(1600, 900), shape.GetSize(1600, 1200));
  }

  [Fact]
  public void AProjectionWithAnotherShapeHasAnotherGridInTheSameWindow()
    => Assert.NotEqual(AirShape.Create(Orthographic(16, 9), 1600, 900).GetSize(1600, 900),
      AirShape.Create(Orthographic(4, 3), 1600, 900).GetSize(1600, 900));

  private static Matrix4x4 Orthographic(float width, float height, float size = 20)
    => Matrix4x4.CreateOrthographic(size * width / height, size, 0.1f, 80);

  private static Matrix4x4 Perspective(float width, float height)
    => Matrix4x4.CreatePerspectiveFieldOfView(0.5f, width / height, 0.1f, 200);
}
