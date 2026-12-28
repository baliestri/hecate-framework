// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Network;

namespace Prototype.Authentication.Messages;

/// <summary>Reads what more than one message has. Data from the network is checked before anything uses it.</summary>
internal static class Fields {
  /// <summary>A ticket is 32 bytes in base64, which are 44 characters.</summary>
  private const int LONGEST_TICKET = 64;

  public static string ReadName(ref PacketReader reader) {
    var name = reader.ReadString();
    return Accounts.IsName(name) ? name : throw new ProtocolException("Not a name of an account.");
  }

  public static string ReadPassword(ref PacketReader reader) {
    var password = reader.ReadString();
    return Accounts.IsPassword(password) ? password : throw new ProtocolException("Not a password.");
  }

  public static string ReadTicket(ref PacketReader reader) {
    var ticket = reader.ReadString();
    return ticket.Length is > 0 and <= LONGEST_TICKET ? ticket : throw new ProtocolException("Not a ticket.");
  }
}
