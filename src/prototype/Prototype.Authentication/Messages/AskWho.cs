// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Network;

namespace Prototype.Authentication.Messages;

/// <summary>Asks who is in. Only who signed in may ask.</summary>
public sealed record AskWho : IReadableMessage<AskWho> {
  /// <inheritdoc />
  public void Write(PacketWriter writer) { }

  /// <inheritdoc />
  public static AskWho Read(ref PacketReader reader)
    => new();
}
