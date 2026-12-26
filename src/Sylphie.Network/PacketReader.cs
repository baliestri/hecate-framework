// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;

namespace Sylphie.Network;

/// <summary>Reads what <see cref="PacketWriter" /> wrote, rejecting truncated or invalid data.</summary>
[StructLayout(LayoutKind.Auto)]
public ref struct PacketReader(ReadOnlySpan<byte> data) {
  private readonly static UTF8Encoding _encoding = new(false, true);
  private ReadOnlySpan<byte> _rest = data;

  public byte ReadByte()
    => Take(1)[0];

  public ushort ReadUInt16()
    => BinaryPrimitives.ReadUInt16LittleEndian(Take(sizeof(ushort)));

  public uint ReadUInt32()
    => BinaryPrimitives.ReadUInt32LittleEndian(Take(sizeof(uint)));

  public int ReadInt32()
    => BinaryPrimitives.ReadInt32LittleEndian(Take(sizeof(int)));

  public long ReadInt64()
    => BinaryPrimitives.ReadInt64LittleEndian(Take(sizeof(long)));

  public string ReadString() {
    try { return _encoding.GetString(Take(ReadUInt16())); }
    catch (DecoderFallbackException error) { throw new ProtocolException("The text is not valid UTF-8.", error); }
  }

  /// <summary>Verifies that nothing is left to read.</summary>
  public readonly void Complete() {
    if (!_rest.IsEmpty) { throw new ProtocolException($"The message has {_rest.Length} bytes left."); }
  }

  private ReadOnlySpan<byte> Take(int count) {
    if (_rest.Length < count) { throw new ProtocolException("The message ended too early."); }

    var taken = _rest[..count];
    _rest = _rest[count..];
    return taken;
  }
}
