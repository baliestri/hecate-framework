// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Buffers.Binary;
using System.Numerics;
using System.Text.Json;
using Sylphie.Assets;

namespace Prototype.Watermill;

/// <summary>
///   Reads the colors that <c>build_models.py</c> gives to the vertices. <see cref="ModelLoader" /> ignores them, so this
///   looks for them in the same file.
/// </summary>
internal static class VertexColors {
  private const int HEADER = 12;
  private const int CHUNK_HEADER = 8;
  private const int BYTE = 5121;
  private const int SHORT = 5123;

  /// <summary>Returns the meshes of a model with the colors of its file, which are half of what they mean.</summary>
  public static MeshData[] Apply(ModelData model, byte[] file) {
    var length = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(HEADER));
    using var document = JsonDocument.Parse(file.AsMemory(HEADER + CHUNK_HEADER, length));
    var data = file.AsMemory(HEADER + CHUNK_HEADER + length + CHUNK_HEADER);
    var root = document.RootElement;
    return [
      .. model.Meshes.Zip(root.GetProperty("meshes").EnumerateArray(), (mesh, element) => mesh with {
        Vertices = [
          .. mesh.Vertices.Zip(element.GetProperty("primitives").EnumerateArray()
            .SelectMany(primitive => Read(root, primitive, data)), (vertex, color) => vertex with { Color = color })
        ]
      })
    ];
  }

  private static IEnumerable<Vector4> Read(JsonElement root, JsonElement primitive, ReadOnlyMemory<byte> data) {
    var accessor = root.GetProperty("accessors")[primitive.GetProperty("attributes").GetProperty("COLOR_0").GetInt32()];
    var view = root.GetProperty("bufferViews")[accessor.GetProperty("bufferView").GetInt32()];
    var kind = accessor.GetProperty("componentType").GetInt32();
    var channels = accessor.GetProperty("type").GetString() is "VEC4" ? 4 : 3;
    var size = kind is BYTE ? 1 : kind is SHORT ? 2 : 4;
    var stride = GetNumber(view, "byteStride") is var bytes and > 0 ? bytes : size * channels;
    var start = GetNumber(view, "byteOffset") + GetNumber(accessor, "byteOffset");
    for (var index = 0; index < accessor.GetProperty("count").GetInt32(); index++) {
      var place = data.Slice(start + index * stride, size * channels);
      yield return new Vector4(Get(place, 0) * 2, Get(place, 1) * 2, Get(place, 2) * 2,
        channels > 3 ? Get(place, 3) : 0);
    }

    float Get(ReadOnlyMemory<byte> place, int channel) {
      var number = place.Span[(channel * size)..];
      return kind switch {
        BYTE => number[0] / (float)byte.MaxValue,
        SHORT => BinaryPrimitives.ReadUInt16LittleEndian(number) / (float)ushort.MaxValue,
        var _ => BinaryPrimitives.ReadSingleLittleEndian(number)
      };
    }
  }

  private static int GetNumber(JsonElement element, string name)
    => element.TryGetProperty(name, out var value) ? value.GetInt32() : 0;
}
