// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Buffers.Binary;
using System.Text;

namespace Sylphie.Tests.Assets;

/// <summary>Builds WAV files, valid or not.</summary>
internal static class TestWave {
  public const short PCM = 1;
  public const short FLOAT = 3;
  public const short EXTENSIBLE = -2;

  /// <summary>Returns a file with a format, a chunk that readers must skip, and the samples.</summary>
  public static byte[] Create(short encoding, short channels, int rate, short bits, params byte[] samples)
    => Join(Format(encoding, channels, rate, bits), Chunk("LIST", 1, 2, 3), Chunk("data", samples));

  /// <summary>Puts chunks inside a file.</summary>
  public static byte[] Join(params byte[][] chunks) {
    byte[] content = [.. "WAVE"u8, .. chunks.SelectMany(chunk => chunk)];
    return [.. "RIFF"u8, .. Number(content.Length), .. content];
  }

  /// <summary>Returns a chunk, with the extra byte that follows an odd size.</summary>
  public static byte[] Chunk(string name, params byte[] content)
    => [.. Encoding.ASCII.GetBytes(name), .. Number(content.Length), .. content, .. new byte[content.Length % 2]];

  public static byte[] Format(short encoding, short channels, int rate, short bits) {
    var frame = (short)(channels * bits / 8);
    byte[] basic = [
      .. Number(encoding), .. Number(channels), .. Number(rate), .. Number(rate * frame), .. Number(frame),
      .. Number(bits)
    ];
    // The real encoding of an extensible format comes later, at the beginning of an identifier of 16 bytes.
    return encoding == EXTENSIBLE
      ? Chunk("fmt ", [.. basic, .. Number((short)22), .. Number(bits), .. Number(0), .. Number(PCM), .. new byte[14]])
      : Chunk("fmt ", basic);
  }

  public static byte[] Number(int value) {
    var bytes = new byte[4];
    BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
    return bytes;
  }

  public static byte[] Number(float value)
    => Number(BitConverter.SingleToInt32Bits(value));

  private static byte[] Number(short value) {
    var bytes = new byte[2];
    BinaryPrimitives.WriteInt16LittleEndian(bytes, value);
    return bytes;
  }
}
