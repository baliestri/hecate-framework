// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Network;

/// <summary>Message types of a protocol. Register all of them before opening connections.</summary>
/// <remarks>A frame is the message type (uint8) and its content.</remarks>
public sealed class MessageCatalog {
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
    writer.WriteByte(id);
    message.Write(writer);
    return writer.Written.ToArray();
  }

  /// <summary>Reads a complete frame.</summary>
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
