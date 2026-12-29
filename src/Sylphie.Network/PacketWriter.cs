// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Buffers;
using System.Buffers.Binary;
using System.Text;

namespace Sylphie.Network;

/// <summary>Writes little-endian values one after the other.</summary>
public sealed class PacketWriter {
  private readonly static UTF8Encoding _encoding = new(false, true);
  private readonly ArrayBufferWriter<byte> _buffer = new();

  /// <summary>Everything written so far. Writing again makes it invalid.</summary>
  public ReadOnlySpan<byte> Written => _buffer.WrittenSpan;

  /// <summary>Writes an unsigned integer of 8 bits.</summary>
  public void WriteByte(byte value) {
    _buffer.GetSpan(1)[0] = value;
    _buffer.Advance(1);
  }

  /// <summary>Writes an unsigned integer of 16 bits.</summary>
  public void WriteUInt16(ushort value) {
    BinaryPrimitives.WriteUInt16LittleEndian(_buffer.GetSpan(sizeof(ushort)), value);
    _buffer.Advance(sizeof(ushort));
  }

  /// <summary>Writes an unsigned integer of 32 bits.</summary>
  public void WriteUInt32(uint value) {
    BinaryPrimitives.WriteUInt32LittleEndian(_buffer.GetSpan(sizeof(uint)), value);
    _buffer.Advance(sizeof(uint));
  }

  /// <summary>Writes an integer of 32 bits.</summary>
  public void WriteInt32(int value) {
    BinaryPrimitives.WriteInt32LittleEndian(_buffer.GetSpan(sizeof(int)), value);
    _buffer.Advance(sizeof(int));
  }

  /// <summary>Writes an integer of 64 bits.</summary>
  public void WriteInt64(long value) {
    BinaryPrimitives.WriteInt64LittleEndian(_buffer.GetSpan(sizeof(long)), value);
    _buffer.Advance(sizeof(long));
  }

  /// <summary>Writes the size in bytes followed by the text in UTF-8.</summary>
  public void WriteString(string value) {
    ArgumentNullException.ThrowIfNull(value);
    WriteUInt16(checked((ushort)_encoding.GetByteCount(value)));
    _encoding.GetBytes(value, _buffer);
  }
}
