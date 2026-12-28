// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Network;

namespace Prototype.Network.Messages;

/// <summary>Asks for a change of the counter. The server decides.</summary>
/// <param name="Amount">How much to add, or to take when it is negative.</param>
public sealed record Add(int Amount) : IReadableMessage<Add> {
  /// <inheritdoc />
  public void Write(PacketWriter writer)
    => writer.WriteInt32(Amount);

  /// <inheritdoc />
  public static Add Read(ref PacketReader reader) {
    var amount = reader.ReadInt32();
    // Data from the network is checked before anything uses it.
    return amount is not 0 and >= -CounterProtocol.LARGEST_ADD and <= CounterProtocol.LARGEST_ADD
      ? new Add(amount)
      : throw new ProtocolException($"Nobody may add {amount}.");
  }
}
