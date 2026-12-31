// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Buffers.Binary;
using System.IO.Compression;

namespace Sylphie.Tests.Assets;

/// <summary>Builds small PNG files with the pixels that a test needs.</summary>
internal static class TestImage {
  /// <summary>Returns a file with one row.</summary>
  /// <param name="pixels">Red, green, blue, and alpha of each pixel.</param>
  public static byte[] Create(params byte[] pixels) {
    using var row = new MemoryStream();
    using (var compressed = new ZLibStream(row, CompressionLevel.Optimal, true)) {
      compressed.WriteByte(0); // The row has no filter.
      compressed.Write(pixels);
    }

    var header = new byte[13];
    BinaryPrimitives.WriteInt32BigEndian(header, pixels.Length / 4);
    BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), 1);
    (header[8], header[9]) = (8, 6); // Bits of each channel, and the kind of color.
    return [
      0x89, .. "PNG\r\n"u8, 0x1A, 0x0A, .. Chunk("IHDR"u8, header), .. Chunk("IDAT"u8, row.ToArray()),
      .. Chunk("IEND"u8, [])
    ];
  }

  /// <summary>The decoder does not look at the checksum.</summary>
  private static byte[] Chunk(ReadOnlySpan<byte> name, byte[] content) {
    var length = new byte[4];
    BinaryPrimitives.WriteInt32BigEndian(length, content.Length);
    return [.. length, .. name, .. content, 0, 0, 0, 0];
  }
}
