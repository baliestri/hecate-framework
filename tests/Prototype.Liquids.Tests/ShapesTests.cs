// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;

namespace Prototype.Liquids.Tests;

public sealed class ShapesTests {
  /// <summary>A liquid is only seen from its front, and so is everything under it.</summary>
  [Fact]
  public void EveryFaceLooksAwayFromTheShape()
    => Assert.All([Shapes.CreateGround(), Shapes.CreateSurface(), Shapes.CreateBox()], mesh =>
    {
      for (var index = 0; index < mesh.Indices.Length; index += 3) {
        var (first, second, third) = (mesh.Vertices[mesh.Indices[index]], mesh.Vertices[mesh.Indices[index + 1]],
          mesh.Vertices[mesh.Indices[index + 2]]);
        var front = Vector3.Cross(second.Position - first.Position, third.Position - first.Position);
        Assert.True(Vector3.Dot(front, first.Normal) > 0);
      }
    });

  /// <summary>Otherwise the border of the surface of the pond would be seen.</summary>
  [Fact]
  public void ThePondIsInsideItsSurface() {
    for (var angle = 0f; angle < MathF.Tau; angle += 0.01f) {
      var (z, x) = MathF.SinCos(angle);
      Assert.Equal(0, Shapes.GetHeight(x * 8.2f, z * 8.2f));
    }
  }

  [Fact]
  public void ThePondHasDeepAndShallowWater() {
    Assert.True(Shapes.GetHeight(0, 0) < -1.4f);
    Assert.InRange(Shapes.GetHeight(2.4f, -1.2f), -0.6f, LiquidStage.LEVEL + 0.1f);
  }

  [Fact]
  public void TheImagesHaveAMaskThatReachesTheBottom()
    => Assert.All([Shapes.CreateBird(), Shapes.CreateReeds()], image =>
    {
      Assert.Equal((12, 16), (image.Width, image.Height));
      Assert.Contains(255, GetAlphas(image).TakeLast(image.Width));
      Assert.Contains(0, GetAlphas(image));
    });

  [Fact]
  public void ThePuffVanishesAtItsBorder() {
    var image = Shapes.CreatePuff();
    Assert.All(GetAlphas(image).Take(image.Width), alpha => Assert.InRange(alpha, 0, 4));
    Assert.True(GetAlphas(image).Max() > 200);
  }

  private static IEnumerable<int> GetAlphas(ImageData image)
    => image.Pixels.Where((_, index) => index % 4 == 3).Select(alpha => (int)alpha);
}
