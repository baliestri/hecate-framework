// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Network;

namespace Prototype.Authentication.Messages;

/// <summary>Last message to a client that may not stay.</summary>
/// <param name="Reason">Why.</param>
public sealed record Refused(RefusalReason Reason) : IReadableMessage<Refused> {
  /// <inheritdoc />
  public void Write(PacketWriter writer)
    => writer.WriteByte((byte)Reason);

  /// <inheritdoc />
  public static Refused Read(ref PacketReader reader) {
    var reason = (RefusalReason)reader.ReadByte();
    return Enum.IsDefined(reason) ? new Refused(reason) : throw new ProtocolException("Unknown reason of a refusal.");
  }
}
