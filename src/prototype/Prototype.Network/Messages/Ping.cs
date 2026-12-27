// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Network;

namespace Prototype.Network.Messages;

/// <summary>Asks for an answer, which measures the delay and shows that both sides are there.</summary>
/// <param name="Timestamp">Time of the client, which only the client understands.</param>
public sealed record Ping(long Timestamp) : IReadableMessage<Ping> {
  /// <inheritdoc />
  public void Write(PacketWriter writer)
    => writer.WriteInt64(Timestamp);

  /// <inheritdoc />
  public static Ping Read(ref PacketReader reader)
    => new(reader.ReadInt64());
}
