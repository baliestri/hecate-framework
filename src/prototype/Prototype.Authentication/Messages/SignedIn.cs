// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Network;

namespace Prototype.Authentication.Messages;

/// <summary>Who is in, as an answer to <see cref="AskWho" />.</summary>
/// <param name="Names">Names of the accounts, in order.</param>
public sealed record SignedIn(IReadOnlyList<string> Names) : IReadableMessage<SignedIn> {
  /// <inheritdoc />
  public void Write(PacketWriter writer) {
    writer.WriteUInt16(checked((ushort)Names.Count));
    foreach (var name in Names) writer.WriteString(name);
  }

  /// <inheritdoc />
  public static SignedIn Read(ref PacketReader reader) {
    var count = reader.ReadUInt16();
    var names = new List<string>();
    for (var index = 0; index < count; index++) names.Add(Fields.ReadName(ref reader));

    return new SignedIn(names);
  }
}
