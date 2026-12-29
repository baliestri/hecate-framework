// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Network;

namespace Sylphie.Tests.Network;

/// <summary>Message that exists only here, to show that the module does not depend on a game.</summary>
public sealed record Note(int Number, string Text) : IReadableMessage<Note> {
  public void Write(PacketWriter writer) {
    writer.WriteInt32(Number);
    writer.WriteString(Text);
  }

  public static Note Read(ref PacketReader reader)
    => new(reader.ReadInt32(), reader.ReadString());
}
