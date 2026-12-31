// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;

namespace Prototype.Images.Tests;

public sealed class ModelsTests {
  private readonly static ModelData _data = ModelLoader.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "Models",
    Models.FILE));

  private readonly static MeshData[] _meshes = Models.Sort(_data);

  [Fact]
  public void EachModelHasItsMesh()
    => Assert.Equal(Enum.GetNames<Model>(), _meshes.Select(mesh => mesh.Name), StringComparer.Ordinal);

  [Fact]
  public void AMissingMeshIsAnError() {
    var error = Assert.Throws<AssetException>(() => Models.Sort(_data with { Meshes = _meshes[1..] }));
    Assert.Contains("'House'", error.Message, StringComparison.Ordinal);
  }

  /// <summary>What the materials of Blender become, which nothing else checks with a file that it exported.</summary>
  [Theory]
  [InlineData(Model.House, 128, 64, ImageFilter.Nearest, null)]
  [InlineData(Model.Fence, 16, 16, ImageFilter.Nearest, 0.5f)]
  [InlineData(Model.SmoothHouse, 128, 64, ImageFilter.Linear, null)]
  [InlineData(Model.SmoothFence, 16, 16, ImageFilter.Linear, 0.5f)]
  public void EachModelHasItsImageItsFilterAndItsMask(Model model, int width, int height, ImageFilter filter,
    float? cutoff) {
    var mesh = _meshes[(int)model];
    var image = _data.Images[Assert.NotNull(mesh.Image)];
    Assert.Equal((width, height, filter, cutoff), (image.Width, image.Height, image.Filter, mesh.AlphaCutoff));
  }

  /// <summary>The filter reads one pixel beyond each part. Without a margin there, the parts would mix.</summary>
  [Theory]
  [InlineData(Model.House)]
  [InlineData(Model.SmoothHouse)]
  public void EveryPartOfTheHouseHasAMargin(Model model) {
    var mesh = _meshes[(int)model];
    var image = _data.Images[Assert.NotNull(mesh.Image)];
    var size = new Vector2(image.Width, image.Height);
    for (var index = 0; index < mesh.Indices.Length; index += 3) {
      var corners = mesh.Indices.AsSpan(index, 3).ToArray()
        .Select(corner => mesh.Vertices[corner].TextureCoordinate * size).ToArray();
      var low = corners.Aggregate(Vector2.Min) - Vector2.One;
      var high = corners.Aggregate(Vector2.Max) + Vector2.One;
      for (var row = (int)MathF.Round(low.Y); row < (int)MathF.Round(high.Y); row++)
        for (var column = (int)MathF.Round(low.X); column < (int)MathF.Round(high.X); column++)
          Assert.NotEqual([255, 0, 255], image.Pixels.AsSpan((row * image.Width + column) * 4, 3).ToArray());
    }
  }

  [Fact]
  public void TheFenceHasHoles() {
    var image = _data.Images[Assert.NotNull(_meshes[(int)Model.Fence].Image)];
    var alphas = Enumerable.Range(0, image.Width * image.Height).Select(index => image.Pixels[index * 4 + 3]).ToArray();
    Assert.Contains((byte)0, alphas);
    Assert.Contains((byte)255, alphas);
  }

  [Fact]
  public void EveryFaceOfTheHouseLooksOutside() {
    var mesh = _meshes[(int)Model.House];
    for (var index = 0; index < mesh.Indices.Length; index += 3) {
      var (first, second, third) = (mesh.Vertices[mesh.Indices[index]], mesh.Vertices[mesh.Indices[index + 1]],
        mesh.Vertices[mesh.Indices[index + 2]]);
      var normal = Vector3.Cross(second.Position - first.Position, third.Position - first.Position);
      Assert.Equal(1, Vector3.Dot(Vector3.Normalize(normal), first.Normal), 3);
      // The walls surround the center, and what is above them has a side that looks down.
      if (MathF.Abs(first.Normal.Y) < 0.01f) {
        Assert.True(Vector3.Dot(first.Normal, first.Position with { Y = 0 }) > 0);
      }
    }
  }
}
