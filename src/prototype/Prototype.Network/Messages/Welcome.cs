// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Network;

namespace Prototype.Network.Messages;

/// <summary>Answer to a client that may stay.</summary>
/// <param name="Player">Number of the client in the server.</param>
/// <param name="Value">Value of the counter.</param>
public sealed record Welcome(int Player, int Value) : IReadableMessage<Welcome> {
  /// <inheritdoc />
  public void Write(PacketWriter writer) {
    ArgumentNullException.ThrowIfNull(writer);
    writer.WriteInt32(Player);
    writer.WriteInt32(Value);
  }

  /// <inheritdoc />
  public static Welcome Read(ref PacketReader reader)
    => new(reader.ReadInt32(), reader.ReadInt32());
}
