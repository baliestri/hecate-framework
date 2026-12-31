// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;
using Sylphie.Assets;

namespace Sylphie.Tests.Assets;

/// <summary>What a model file says about the images of its meshes.</summary>
public sealed class ModelTextureTests {
  private const string PLAIN = """{"pbrMetallicRoughness":{"baseColorFactor":[0.5,0.25,1,1]}}""";

  public static TheoryData<string?, string?> Mixed
    => new() {
      { Textured(0), Textured(4) }, // Another image.
      { Textured(0), PLAIN },
      { PLAIN, Textured(0) },
      { Textured(0), null },
      { Textured(0), Textured(1) }, // Another filter.
      { Masked(0), Masked(0, ",\"alphaCutoff\":0.25") },
      { Textured(0), Masked(0) }
    };

  [Fact]
  public void AModelWithoutImagesIsAsItWas() {
    var model = Read(PLAIN, """{"alphaMode":"BLEND"}""", null);
    var mesh = Assert.Single(model.Meshes);
    Assert.Empty(model.Images);
    Assert.Equal((null, null), (mesh.Image, mesh.AlphaCutoff));
    Assert.All(mesh.Vertices, vertex => Assert.Equal(Vector2.Zero, vertex.TextureCoordinate));
    Assert.Equal([new Vector4(0.5f, 0.25f, 1, 0), new Vector4(1, 1, 1, 0), new Vector4(1, 1, 1, 0)],
      mesh.Vertices.Chunk(3).Select(triangle => triangle[0].Color));
  }

  /// <summary>A mask has nothing to leave out without an image, so the mesh is whole, as it always was.</summary>
  [Fact]
  public void AMaskNeedsAnImage()
    => Assert.Null(Assert.Single(Read("""{"alphaMode":"MASK"}""").Meshes).AlphaCutoff);

  [Fact]
  public void ReadsTheImageAndTheCoordinates() {
    var model = Read(Textured(0, factor: "0.5,0.25,1,1"));
    var mesh = Assert.Single(model.Meshes);
    Assert.Equal((0, null), (mesh.Image, mesh.AlphaCutoff));
    Assert.Equal((4, 1), (model.Images[0].Width, model.Images[0].Height));
    Assert.Equal([Vector2.Zero, Vector2.UnitX, new Vector2(0, 2.5f)], GetCoordinates(mesh));
    Assert.Equal(new Vector4(0.5f, 0.25f, 1, 0), mesh.Vertices[0].Color);
  }

  [Fact]
  public void ReadsTheCoordinatesThatTheMaterialAsksFor()
    => Assert.Equal([new Vector2(0.5f), new Vector2(0.25f, 0.5f), new Vector2(0.5f, 0.75f)],
      GetCoordinates(Read(Textured(0, ",\"texCoord\":1")).Meshes[0]));

  /// <summary>What is opaque ignores the alpha, even where the color of a pixel is hidden by it.</summary>
  [Fact]
  public void AnOpaqueImageKeepsItsColors()
    => Assert.Equal([200, 100, 50, 255, 200, 100, 50, 255, 200, 100, 50, 255, 200, 100, 50, 255],
      Assert.Single(Read(Textured(0)).Images).Pixels);

  [Fact]
  public void AMaskedImageKeepsItsColorsAndItsAlpha()
    => Assert.Equal(TestModel.FirstPixels, Assert.Single(Read(Masked(0)).Images).Pixels);

  [Theory]
  [InlineData("", "1", 0.5f)] // The one of the format.
  [InlineData(",\"alphaCutoff\":0", "1", 0f)]
  [InlineData(",\"alphaCutoff\":0.25", "1", 0.25f)]
  [InlineData(",\"alphaCutoff\":1", "1", 1f)]
  [InlineData(",\"alphaCutoff\":1.5", "1", 1.5f)]
  [InlineData(",\"alphaCutoff\":0.25", "0.5", 0.5f)]
  [InlineData(",\"alphaCutoff\":0.5", "0.25", 2f)]
  [InlineData(",\"alphaCutoff\":0", "0", 0f)]
  [InlineData(",\"alphaCutoff\":0.5", "0", float.PositiveInfinity)]
  public void TheLimitCountsTheAlphaOfTheMaterial(string cutoff, string alpha, float expected)
    => Assert.Equal(expected, Read(Masked(0, cutoff, $"1,1,1,{alpha}")).Meshes[0].AlphaCutoff);

  [Theory]
  [InlineData(0, ImageFilter.Linear)] // Without a sampler.
  [InlineData(1, ImageFilter.Nearest)] // The one to reduce it asks for smaller versions.
  [InlineData(2, ImageFilter.Linear)] // The one to reduce it is the other.
  [InlineData(3, ImageFilter.Linear)] // Only with one to reduce it.
  public void TheFilterIsTheOneToEnlarge(int texture, ImageFilter expected)
    => Assert.Equal(expected, Assert.Single(Read(Textured(texture)).Images).Filter);

  [Fact]
  public void MaterialsOfAMeshCanShareAnImage() {
    var model = Read(Textured(0), Textured(0, factor: "0,1,0,1"), Textured(0, ",\"texCoord\":1"));
    var mesh = Assert.Single(model.Meshes);
    Assert.Single(model.Images);
    Assert.Equal((9, 0), (mesh.Vertices.Length, mesh.Image));
    Assert.Equal(new Vector4(0, 1, 0, 0), mesh.Vertices[3].Color);
    Assert.Equal(new Vector2(0.5f), mesh.Vertices[6].TextureCoordinate);
  }

  /// <summary>The same limit can come from two materials that are written in different ways.</summary>
  [Fact]
  public void MaterialsOfAMeshCanShareAMask()
    => Assert.Equal(0.5f,
      Read(Masked(0), Masked(0, ",\"alphaCutoff\":0.25", "1,1,1,0.5")).Meshes[0].AlphaCutoff);

  [Theory]
  [MemberData(nameof(Mixed))]
  public void AMeshHasOneWayToShowAnImage(string? first, string? second) {
    var error = Assert.Throws<AssetException>(() => Read(first, second));
    Assert.Contains("Mesh 'Shape'", error.Message, StringComparison.Ordinal);
    Assert.Contains("Divide it into one object for each", error.Message, StringComparison.Ordinal);
  }

  [Theory]
  [InlineData("BLEND", 0, "", "blend")]
  [InlineData("OPAQUE", 5, "", "repeat")]
  [InlineData("OPAQUE", 6, "", "repeat")]
  [InlineData("OPAQUE", 0, ",\"extensions\":{\"KHR_texture_transform\":{\"scale\":[2,2]}}", "transform")]
  [InlineData("OPAQUE", 7, "", "image")]
  public void RefusesWhatIsNotSupported(string mode, int texture, string options, string reason) {
    var error = Assert.Throws<AssetException>(() => Read(Create(mode, texture, "", "1,1,1,1", options)));
    Assert.StartsWith("Cannot load model 'test.glb': ", error.Message, StringComparison.Ordinal);
    Assert.Contains(reason, error.Message, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("'Wood'", error.Message, StringComparison.Ordinal);
  }

  [Fact]
  public void NeedsTheCoordinatesThatTheMaterialAsksFor() {
    var error = Assert.Throws<AssetException>(() => ModelLoader.Read(
      TestModel.CreateTextured([Textured(0, ",\"texCoord\":1")], ",\"TEXCOORD_0\":2"), "test.glb"));
    Assert.Contains("Mesh 'Shape'", error.Message, StringComparison.Ordinal);
    Assert.Contains("TEXCOORD_1", error.Message, StringComparison.Ordinal);
  }

  /// <summary>The renderer reads the vertices by the place of each value.</summary>
  [Fact]
  public void TheCoordinatesAreTheLastValuesOfAVertex() {
    var vertex = new MeshVertex(new Vector3(1, 2, 3), new Vector3(4, 5, 6), new Vector4(7, 8, 9, 10)) {
      TextureCoordinate = new Vector2(11, 12)
    };
    Assert.Equal(Enumerable.Range(1, 12).Select(value => (float)value),
      MemoryMarshal.Cast<MeshVertex, float>([vertex]).ToArray());
  }

  private static Vector2[] GetCoordinates(MeshData mesh)
    => [.. mesh.Vertices.Select(vertex => vertex.TextureCoordinate)];

  private static ModelData Read(params string?[] materials)
    => ModelLoader.Read(TestModel.CreateTextured(materials), "test.glb");

  private static string Textured(int index, string texture = "", string factor = "1,1,1,1")
    => Create("OPAQUE", index, "", factor, texture);

  private static string Masked(int index, string cutoff = "", string factor = "1,1,1,1")
    => Create("MASK", index, cutoff, factor, "");

  private static string Create(string mode, int index, string cutoff, string factor, string texture)
    => $$"""
      {"name":"Wood","alphaMode":"{{mode}}"{{cutoff}},"pbrMetallicRoughness":{"baseColorFactor":[{{factor}}],
      "baseColorTexture":{"index":{{index}} {{texture}} } } }
      """;
}
