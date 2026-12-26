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

  public ReadOnlySpan<byte> Written => _buffer.WrittenSpan;

  public void WriteByte(byte value) {
    _buffer.GetSpan(1)[0] = value;
    _buffer.Advance(1);
  }

  public void WriteUInt16(ushort value) {
    BinaryPrimitives.WriteUInt16LittleEndian(_buffer.GetSpan(sizeof(ushort)), value);
    _buffer.Advance(sizeof(ushort));
  }

  public void WriteUInt32(uint value) {
    BinaryPrimitives.WriteUInt32LittleEndian(_buffer.GetSpan(sizeof(uint)), value);
    _buffer.Advance(sizeof(uint));
  }

  public void WriteInt32(int value) {
    BinaryPrimitives.WriteInt32LittleEndian(_buffer.GetSpan(sizeof(int)), value);
    _buffer.Advance(sizeof(int));
  }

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
