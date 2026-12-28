// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Text;

namespace Sylphie.Tests.Assets;

/// <summary>Builds the smallest model file: one triangle.</summary>
internal static class TestModel {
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
    var text = Encoding.UTF8.GetBytes(JSON);
    byte[] content = [
      .. Chunk("JSON"u8, [.. text, .. Enumerable.Repeat((byte)' ', (4 - text.Length % 4) % 4)]),
      .. Chunk("BIN\0"u8, numbers)
    ];
    return [.. "glTF"u8, .. BitConverter.GetBytes(2), .. BitConverter.GetBytes(content.Length + 12), .. content];
  }

  private static byte[] Chunk(ReadOnlySpan<byte> name, byte[] content)
    => [.. BitConverter.GetBytes(content.Length), .. name, .. content];
}
