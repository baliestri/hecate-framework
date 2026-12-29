// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Network;

namespace Prototype.Network.Messages;

/// <summary>First message of a client.</summary>
/// <param name="Version">Version of the protocol that it speaks.</param>
public sealed record Hello(uint Version) : IReadableMessage<Hello> {
  /// <inheritdoc />
  public void Write(PacketWriter writer)
    => writer.WriteUInt32(Version);

  /// <inheritdoc />
  public static Hello Read(ref PacketReader reader)
    => new(reader.ReadUInt32());
}
