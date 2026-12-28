// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Network;

namespace Prototype.Authentication.Messages;

/// <summary>Ends the session of who sends it, and its ticket.</summary>
public sealed record Logout : IReadableMessage<Logout> {
  /// <inheritdoc />
  public void Write(PacketWriter writer) { }

  /// <inheritdoc />
  public static Logout Read(ref PacketReader reader)
    => new();
}
