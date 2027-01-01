// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;

namespace Sylphie.Tests.Assets;

/// <summary>What gives a vertex its color and its emission: the material, and the colors of the vertices.</summary>
public sealed class ModelColorTests {
  private const string PLAIN = """{"pbrMetallicRoughness":{"baseColorFactor":[0.5,0.25,1,1]}}""";
  private const string IMAGE = "\"pbrMetallicRoughness\":{\"baseColorTexture\":{\"index\":0}}";

  /// <summary>The same three colors, which are red, half of it, and white, in each format of glTF.</summary>
  public static TheoryData<string, byte[]> Formats
    => new() {
      { Format(5126, 3), Floats(1, 0, 0, 0.5f, 0, 0, 1, 1, 1) },
      { Format(5126, 4), Floats(1, 0, 0, 1, 0.5f, 0, 0, 1, 1, 1, 1, 1) },
      // What is not a number of four bytes has some left over after each corner.
      { Format(5121, 3), [255, 0, 0, 9, 128, 0, 0, 9, 255, 255, 255, 9] },
      { Format(5121, 4), [255, 0, 0, 255, 128, 0, 0, 255, 255, 255, 255, 255] },
      { Format(5123, 3), Shorts(65535, 0, 0, 9, 32768, 0, 0, 9, 65535, 65535, 65535, 9) },
      { Format(5123, 4), Shorts(65535, 0, 0, 65535, 32768, 0, 0, 65535, 65535, 65535, 65535, 65535) }
    };

  [Theory]
  [MemberData(nameof(Formats))]
  public void MultipliesTheColorOfTheMaterial(string format, byte[] data)
    => Assert.Equal([new Vector4(0.5f, 0, 0, 0), new Vector4(0.25f, 0, 0, 0), new Vector4(0.5f, 0.25f, 1, 0)],
      GetColors(new TestColors(format, data, 0), PLAIN),
      (first, second) => Vector4.Distance(first, second) < 0.002f); // Half is not exact in 8 bits.

  [Fact]
  public void OnlySomeTrianglesCanHaveThem() {
    var colors = TestColors.Create(1, 0, 0, 1, 0, 1, 0, 1, 0, 0, 1, 1) with { Triangles = [1] };
    Assert.Equal([
      new Vector4(0.5f, 0.25f, 1, 0), new Vector4(0.5f, 0.25f, 1, 0), new Vector4(0.5f, 0.25f, 1, 0),
      new Vector4(1, 0, 0, 0), new Vector4(0, 1, 0, 0), new Vector4(0, 0, 1, 0),
      new Vector4(1, 1, 1, 0), new Vector4(1, 1, 1, 0), new Vector4(1, 1, 1, 0)
    ], GetColors(colors, PLAIN, null, null));
  }

  [Fact]
  public void AMeshWithAnImageHasThemToo() {
    var mesh = Read(TestColors.Create(1, 0, 0, 1, 0, 1, 0, 1, 0, 0, 1, 1), $"{{{IMAGE}}}");
    Assert.Equal(0, mesh.Image);
    Assert.Equal([new Vector4(1, 0, 0, 0), new Vector4(0, 1, 0, 0), new Vector4(0, 0, 1, 0)],
      mesh.Vertices.Select(vertex => vertex.Color));
  }

  /// <summary>The format asks for it, so a file that has more is not brighter than in other programs.</summary>
  [Fact]
  public void TheyGoFromZeroToOne()
    => Assert.Equal([new Vector4(1, 0, 0.5f, 0), new Vector4(1, 1, 1, 0), new Vector4(0, 0, 0, 0)],
      GetColors(TestColors.Create(2, -1, 0.5f, 1, 1, 1, 1, 1, 0, 0, 0, 1), (string?)null));

  /// <summary>The W of a vertex is the emission of its material, and no transparency.</summary>
  [Fact]
  public void TheirAlphaIsNotAnEmission() {
    var colors = TestColors.Create(1, 1, 1, 0.5f, 1, 1, 1, 0, 1, 1, 1, 1);
    Assert.All(GetColors(colors, (string?)null), color => Assert.Equal(new Vector4(1, 1, 1, 0), color));
    Assert.All(GetColors(colors, """{"emissiveFactor":[1,1,1]}"""), color => Assert.Equal(Vector4.One, color));
    Assert.All(GetColors(colors, $"{{{IMAGE}}}"), color => Assert.Equal(new Vector4(1, 1, 1, 0), color));
  }

  /// <summary>A mask cuts by the alpha of the image alone, so a vertex cannot move its edge.</summary>
  [Fact]
  public void AMaskRefusesTheirAlpha() {
    var material = $$"""{{{IMAGE}},"name":"Leaf","alphaMode":"MASK"}""";
    Assert.Equal(0.5f, Read(TestColors.Create(1, 0, 0, 1, 0, 1, 0, 1, 0, 0, 1, 1), material).AlphaCutoff);
    var error = Assert.Throws<AssetException>(()
      => Read(TestColors.Create(1, 1, 1, 1, 1, 1, 1, 0.5f, 1, 1, 1, 1), material));
    Assert.Contains("Material 'Leaf'", error.Message, StringComparison.Ordinal);
    Assert.Contains("alpha", error.Message, StringComparison.Ordinal);
  }

  /// <summary>The brightest channel counts, as the renderer has one number for all of them.</summary>
  [Theory]
  [InlineData("[0,0,0]", "", 0)]
  [InlineData("[1,1,1]", "", 1)]
  [InlineData("[0.25,0.5,0]", "", 0.5f)]
  [InlineData("[1,0.5,0.25]", "3", 3)]
  [InlineData("[0.5,0.5,0.5]", "3", 1.5f)]
  public void TheEmissionIsTheFactorTimesTheStrength(string factor, string strength, float expected) {
    var extension = strength.Length > 0
      ? $$$""","extensions":{"KHR_materials_emissive_strength":{"emissiveStrength":{{{strength}}}}}"""
      : "";
    Assert.All(GetColors(null, $$"""{"emissiveFactor":{{factor}}{{extension}}}"""),
      color => Assert.Equal(expected, color.W));
  }

  private static IEnumerable<Vector4> GetColors(TestColors? colors, params string?[] materials)
    => Read(colors, materials).Vertices.Select(vertex => vertex.Color);

  private static MeshData Read(TestColors? colors, params string?[] materials)
    => Assert.Single(ModelLoader.Read(TestModel.CreateTextured(materials, colors: colors), "test.glb").Meshes);

  private static string Format(int component, int channels)
    => $"\"componentType\":{component},\"type\":\"VEC{channels}\"{(component is 5126 ? "" : ",\"normalized\":true")}";

  private static byte[] Floats(params float[] values)
    => [.. values.SelectMany(BitConverter.GetBytes)];

  private static byte[] Shorts(params ushort[] values)
    => [.. values.SelectMany(BitConverter.GetBytes)];
}
