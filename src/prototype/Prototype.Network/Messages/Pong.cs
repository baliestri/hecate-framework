// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Network;

namespace Prototype.Network.Messages;

/// <summary>Answer to a <see cref="Ping" />.</summary>
/// <param name="Timestamp">What came in the question.</param>
public sealed record Pong(long Timestamp) : IReadableMessage<Pong> {
  /// <inheritdoc />
  public void Write(PacketWriter writer)
    => writer.WriteInt64(Timestamp);

  /// <inheritdoc />
  public static Pong Read(ref PacketReader reader)
    => new(reader.ReadInt64());
}
