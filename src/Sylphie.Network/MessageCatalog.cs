// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Buffers.Binary;

namespace Sylphie.Network;

/// <summary>Message types of a protocol. Register all of them before opening connections.</summary>
/// <remarks>A frame is the size of the rest (uint16), the message type (uint8) and its content.</remarks>
public sealed class MessageCatalog {
  internal const int HEADER_SIZE = sizeof(ushort);
  private readonly Dictionary<Type, byte> _ids = [];
  private readonly Dictionary<byte, MessageReader> _readers = [];

  /// <summary>Gives a number to a type of message. Both sides must use the same one.</summary>
  public MessageCatalog Register<T>(byte id) where T : IReadableMessage<T> {
    _readers.Add(id, static (ref reader) => T.Read(ref reader));
    _ids.Add(typeof(T), id);
    return this;
  }

  /// <summary>Returns the complete frame of a message.</summary>
  public byte[] Encode(IMessage message) {
    ArgumentNullException.ThrowIfNull(message);
    if (!_ids.TryGetValue(message.GetType(), out var id)) {
      throw new ArgumentException($"{message.GetType().Name} is not registered.", nameof(message));
    }

    var writer = new PacketWriter();
    writer.WriteUInt16(0);
    writer.WriteByte(id);
    message.Write(writer);
    var frame = writer.Written.ToArray();
    BinaryPrimitives.WriteUInt16LittleEndian(frame, checked((ushort)(frame.Length - HEADER_SIZE)));
    return frame;
  }

  /// <summary>Reads the type and content of a frame, without its size.</summary>
  public IMessage Decode(ReadOnlySpan<byte> frame) {
    var reader = new PacketReader(frame);
    var id = reader.ReadByte();
    if (!_readers.TryGetValue(id, out var read)) { throw new ProtocolException($"Unknown message type {id}."); }

    var message = read(ref reader);
    reader.Complete();
    return message;
  }

  private delegate IMessage MessageReader(ref PacketReader reader);
}
