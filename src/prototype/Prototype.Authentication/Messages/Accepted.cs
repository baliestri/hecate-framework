// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Network;

namespace Prototype.Authentication.Messages;

/// <summary>The client is in.</summary>
/// <param name="Name">Name of the account, as it was written when it was created.</param>
/// <param name="Ticket">What brings the client back without the password.</param>
public sealed record Accepted(string Name, string Ticket) : IReadableMessage<Accepted> {
  /// <inheritdoc />
  public void Write(PacketWriter writer) {
    writer.WriteString(Name);
    writer.WriteString(Ticket);
  }

  /// <inheritdoc />
  public static Accepted Read(ref PacketReader reader)
    => new(Fields.ReadName(ref reader), Fields.ReadTicket(ref reader));

  /// <summary>Returns everything but the ticket, which is worth as much as a password.</summary>
  public override string ToString()
    => $"Accepted {{ Name = {Name} }}";
}
