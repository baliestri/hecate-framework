// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Sylphie.Network;

namespace Prototype.Authentication.Messages;

/// <summary>First message of a client that was in before and comes back.</summary>
/// <param name="Version">Version of the protocol that it speaks.</param>
/// <param name="Ticket">What the server gave when the client signed in.</param>
public sealed record Resume(uint Version, string Ticket) : IReadableMessage<Resume> {
  /// <inheritdoc />
  public void Write(PacketWriter writer) {
    writer.WriteUInt32(Version);
    writer.WriteString(Ticket);
  }

  /// <inheritdoc />
  public static Resume Read(ref PacketReader reader)
    => new(reader.ReadUInt32(), Fields.ReadTicket(ref reader));

  /// <summary>Returns everything but the ticket, which is worth as much as a password.</summary>
  public override string ToString()
    => string.Create(CultureInfo.InvariantCulture, $"Resume {{ Version = {Version} }}");
}
