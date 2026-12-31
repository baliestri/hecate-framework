// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;

namespace Prototype.Hd2d.Tests;

public sealed class ModelsTests {
  private const float DENSITY = 20;

  private readonly static ModelData _data = ModelLoader.Load(Path.Combine(AppContext.BaseDirectory, Models.FILE));
  private readonly static MeshData[] _meshes = Models.Sort(_data);

  public static TheoryData<Model> Everything => new(Enum.GetValues<Model>());

  /// <summary>The models that show parts of one image, instead of one that repeats.</summary>
  public static TheoryData<Model> Painted
    => new(Enum.GetValues<Model>().Except([Model.Grass, Model.Street, Model.Wall, Model.Arch]));

  [Fact]
  public void EachModelHasItsMesh()
    => Assert.Equal(Enum.GetNames<Model>(), _meshes.Select(mesh => mesh.Name), StringComparer.Ordinal);

  [Fact]
  public void AMissingMeshIsAnError() {
    var error = Assert.Throws<AssetException>(() => Models.Sort(_data with { Meshes = _meshes[..^1] }));
    Assert.Contains("'Crate'", error.Message, StringComparison.Ordinal);
  }

  /// <summary>
  ///   A house is one mesh with one image, so that no part of it is seen through another when it vanishes.
  /// </summary>
  [Theory]
  [InlineData(Model.Grass, 160, 160, null)]
  [InlineData(Model.Street, 640, 640, 0.5f)]
  [InlineData(Model.Wall, 60, 64, null)]
  [InlineData(Model.Arch, 60, 64, null)]
  [InlineData(Model.Cottage, 240, 96, null)]
  [InlineData(Model.Workshop, 240, 96, null)]
  [InlineData(Model.Herbalist, 240, 96, null)]
  [InlineData(Model.Lamp, 240, 96, null)]
  public void EachModelHasItsImageAndItsMask(Model model, int width, int height, float? cutoff) {
    var mesh = _meshes[(int)model];
    var image = _data.Images[Assert.NotNull(mesh.Image)];
    Assert.Equal((width, height, ImageFilter.Nearest, cutoff),
      (image.Width, image.Height, image.Filter, mesh.AlphaCutoff));
  }

  /// <summary>
  ///   A part that repeats does it in the mesh, so no face goes out of the image, nor shows what is between the parts.
  ///   The image of the file has no alpha in a mesh without a mask, so this reads the drawing.
  /// </summary>
  [Theory]
  [MemberData(nameof(Painted))]
  public void NoFaceShowsWhatIsBetweenTheParts(Model model) {
    var image = ImageLoader.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "Models", "buildings.png"));
    var size = new Vector2(image.Width, image.Height);
    foreach (var corners in GetTriangles(_meshes[(int)model])) {
      var points = corners.Select(corner => corner.TextureCoordinate * size).ToArray();
      var (low, high) = (points.Aggregate(Vector2.Min), points.Aggregate(Vector2.Max));
      // One more pixel to every side, which is the margin of the parts.
      for (var y = (int)MathF.Round(low.Y) - 1; y < (int)MathF.Round(high.Y) + 1; y++)
        for (var x = (int)MathF.Round(low.X) - 1; x < (int)MathF.Round(high.X) + 1; x++) {
          Assert.True(x >= 0 && y >= 0 && x < image.Width && y < image.Height, $"({x}, {y}) is out of the image.");
          Assert.True(image.Pixels[(y * image.Width + x) * 4 + 3] == 255, $"({x}, {y}) is empty.");
        }
    }
  }

  /// <summary>
  ///   A pixel has the same size in everything, so nothing is stretched. The rows of tiles are over one another, which
  ///   makes them longer by a little.
  /// </summary>
  [Theory]
  [MemberData(nameof(Everything))]
  public void HasTheSamePixelsInEachMeter(Model model) {
    var mesh = _meshes[(int)model];
    var image = _data.Images[Assert.NotNull(mesh.Image)];
    var size = new Vector2(image.Width, image.Height);
    foreach (var corners in GetTriangles(mesh)) {
      var area = Vector3.Cross(corners[1].Position - corners[0].Position, corners[2].Position - corners[0].Position)
        .Length();
      var (first, second) = ((corners[1].TextureCoordinate - corners[0].TextureCoordinate) * size,
        (corners[2].TextureCoordinate - corners[0].TextureCoordinate) * size);
      var pixels = MathF.Abs(first.X * second.Y - first.Y * second.X);
      // The smallest pieces are less than a pixel, where the rounding of the file is what counts.
      if (pixels > 1) { Assert.InRange(MathF.Sqrt(pixels / area), DENSITY * 0.96f, DENSITY * 1.04f); }
    }
  }

  [Theory]
  [MemberData(nameof(Everything))]
  public void EveryFaceIsSeenFromTheSideOfItsNormal(Model model)
    => Assert.All(GetTriangles(_meshes[(int)model]), corners =>
    {
      var normal = Vector3.Cross(corners[1].Position - corners[0].Position, corners[2].Position - corners[0].Position);
      Assert.True(Vector3.Dot(normal, corners[0].Normal) > 0);
    });

  private static IEnumerable<MeshVertex[]> GetTriangles(MeshData mesh)
    => mesh.Indices.Chunk(3).Select(triangle => triangle.Select(index => mesh.Vertices[index]).ToArray());
}
