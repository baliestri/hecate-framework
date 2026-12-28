// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Sylphie.Network;

namespace Prototype.Authentication.Messages;

/// <summary>First message of a client that has the password.</summary>
/// <param name="Version">Version of the protocol that it speaks.</param>
/// <param name="Name">Name of the account.</param>
/// <param name="Password">Password, which only travels encrypted outside this computer.</param>
public sealed record Login(uint Version, string Name, string Password) : IReadableMessage<Login> {
  /// <inheritdoc />
  public void Write(PacketWriter writer) {
    writer.WriteUInt32(Version);
    writer.WriteString(Name);
    writer.WriteString(Password);
  }

  /// <inheritdoc />
  public static Login Read(ref PacketReader reader)
    => new(reader.ReadUInt32(), Fields.ReadName(ref reader), Fields.ReadPassword(ref reader));

  /// <summary>Returns everything but the password, so that it never ends in a log.</summary>
  public override string ToString()
    => string.Create(CultureInfo.InvariantCulture, $"Login {{ Version = {Version}, Name = {Name} }}");
}
