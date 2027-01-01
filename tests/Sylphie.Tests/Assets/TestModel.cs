// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Text;

namespace Sylphie.Tests.Assets;

/// <summary>Builds small model files.</summary>
internal static class TestModel {
  /// <summary>Pixels of the first image: without alpha, almost without it, with half of it, and with all of it.</summary>
  public readonly static byte[] FirstPixels = [200, 100, 50, 0, 200, 100, 50, 64, 200, 100, 50, 128, 200, 100, 50, 255];

  /// <summary>Builds the smallest one: a triangle.</summary>
  public static byte[] Create() {
    byte[] numbers = [
      .. new[] { 0f, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 1, 0, 0, 1 }.SelectMany(BitConverter.GetBytes)
    ];
    const string JSON = """
      {"asset":{"version":"2.0"},"buffers":[{"byteLength":72}],
      "bufferViews":[{"buffer":0,"byteLength":36},{"buffer":0,"byteOffset":36,"byteLength":36}],
      "accessors":[
      {"bufferView":0,"componentType":5126,"count":3,"type":"VEC3","min":[0,0,0],"max":[1,1,0]},
      {"bufferView":1,"componentType":5126,"count":3,"type":"VEC3"}],
      "meshes":[{"name":"Triangle","primitives":[{"attributes":{"POSITION":0,"NORMAL":1}}]}],
      "nodes":[{"name":"Shape","mesh":0}],"scenes":[{"nodes":[0]}],"scene":0}
      """;
    return Join(JSON, numbers);
  }

  /// <summary>Builds a mesh with one triangle for each material, and the images that they can use.</summary>
  /// <remarks>
  ///   The textures are, in this order: the first image without a sampler, with each filter, and with a filter only to
  ///   reduce it; the second image; the first one with its edges repeated, and mirrored; and an image that is damaged.
  /// </remarks>
  /// <param name="materials">Each material, as in the file, or null for none.</param>
  /// <param name="coordinates">The sets of coordinates that the triangles have, as in the file.</param>
  /// <param name="colors">The colors of the corners of some of the triangles, or null for none.</param>
  public static byte[] CreateTextured(IReadOnlyList<string?> materials,
    string coordinates = ""","TEXCOORD_0":2,"TEXCOORD_1":3""", TestColors? colors = null) {
    byte[] first = TestImage.Create(FirstPixels), second = TestImage.Create(0, 0, 255, 255);
    byte[] numbers = [
      .. new[] {
        0f, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 1, 0, 0, 1, // Positions and normals.
        0, 0, 1, 0, 0, 2.5f, 0.5f, 0.5f, 0.25f, 0.5f, 0.5f, 0.75f // Two sets of coordinates.
      }.SelectMany(BitConverter.GetBytes)
    ];
    var used = materials.OfType<string>().ToList();
    var primitives = materials.Select((material, index)
      => $$"""{"attributes":{"POSITION":0,"NORMAL":1{{coordinates}}{{(colors?.Triangles.Contains(index) is true ? ",\"COLOR_0\":4" : "")}}}{{(material is null ? "" : $",\"material\":{used.IndexOf(material)}")}}}""");
    var images = 120 + first.Length + second.Length + 40;
    byte[] padding = new byte[(4 - images % 4) % 4], tail = colors is null ? [] : [.. padding, .. colors.Data];
    var view = colors is null
      ? ""
      : $$""",{"buffer":0,"byteOffset":{{images + padding.Length}},"byteLength":{{colors.Data.Length}},"byteStride":{{colors.Data.Length / 3}}}""";
    var accessor = colors is null ? "" : $$""",{"bufferView":7,"count":3,{{colors.Format}}}""";
    var json = $$"""
      {"asset":{"version":"2.0"},"buffers":[{"byteLength":{{images + tail.Length}}}],
      "extensionsUsed":["KHR_texture_transform","KHR_materials_emissive_strength"],
      "bufferViews":[{"buffer":0,"byteLength":36},{"buffer":0,"byteOffset":36,"byteLength":36},
      {"buffer":0,"byteOffset":72,"byteLength":24},{"buffer":0,"byteOffset":96,"byteLength":24},
      {"buffer":0,"byteOffset":120,"byteLength":{{first.Length}}},
      {"buffer":0,"byteOffset":{{120 + first.Length}},"byteLength":{{second.Length}}},
      {"buffer":0,"byteOffset":{{120 + first.Length + second.Length}},"byteLength":40}{{view}}],
      "accessors":[
      {"bufferView":0,"componentType":5126,"count":3,"type":"VEC3","min":[0,0,0],"max":[1,1,0]},
      {"bufferView":1,"componentType":5126,"count":3,"type":"VEC3"},
      {"bufferView":2,"componentType":5126,"count":3,"type":"VEC2"},
      {"bufferView":3,"componentType":5126,"count":3,"type":"VEC2"}{{accessor}}],
      "images":[{"bufferView":4,"mimeType":"image/png"},{"bufferView":5,"mimeType":"image/png"},
      {"bufferView":6,"mimeType":"image/png"}],
      "samplers":[{"magFilter":9728,"minFilter":9984},{"magFilter":9729,"minFilter":9728},{"minFilter":9728},
      {"wrapS":33071},{"wrapT":33648}],
      "textures":[{"source":0},{"source":0,"sampler":0},{"source":0,"sampler":1},{"source":0,"sampler":2},
      {"source":1},{"source":0,"sampler":3},{"source":0,"sampler":4},{"source":2}],
      {{(used.Count > 0 ? $"\"materials\":[{string.Join(',', used)}]," : "")}}
      "meshes":[{"name":"Shape","primitives":[{{string.Join(',', primitives)}}]}],
      "nodes":[{"name":"Shape","mesh":0}],"scenes":[{"nodes":[0]}],"scene":0}
      """;
    return Join(json, [.. numbers, .. first, .. second, .. first[..40], .. tail]);
  }

  private static byte[] Join(string json, byte[] binary) {
    var text = Encoding.UTF8.GetBytes(json);
    byte[] content = [
      .. Chunk("JSON"u8, [.. text, .. Enumerable.Repeat((byte)' ', (4 - text.Length % 4) % 4)]),
      .. Chunk("BIN\0"u8, [.. binary, .. new byte[(4 - binary.Length % 4) % 4]])
    ];
    return [.. "glTF"u8, .. BitConverter.GetBytes(2), .. BitConverter.GetBytes(content.Length + 12), .. content];
  }

  private static byte[] Chunk(ReadOnlySpan<byte> name, byte[] content)
    => [.. BitConverter.GetBytes(content.Length), .. name, .. content];
}
