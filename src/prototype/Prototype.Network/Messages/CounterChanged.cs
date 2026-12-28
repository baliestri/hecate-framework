// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Network;

namespace Prototype.Network.Messages;

/// <summary>Tells every client about a new value.</summary>
/// <param name="Tick">When it changed, in ticks of the server.</param>
/// <param name="Value">Value of the counter.</param>
public sealed record CounterChanged(long Tick, int Value) : IReadableMessage<CounterChanged> {
  /// <inheritdoc />
  public void Write(PacketWriter writer) {
    ArgumentNullException.ThrowIfNull(writer);
    writer.WriteInt64(Tick);
    writer.WriteInt32(Value);
  }

  /// <inheritdoc />
  public static CounterChanged Read(ref PacketReader reader)
    => new(reader.ReadInt64(), reader.ReadInt32());
}
