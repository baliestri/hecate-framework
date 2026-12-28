// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Network;

namespace Prototype.Network.Messages;

/// <summary>Last message to a client that may not stay.</summary>
/// <param name="Explanation">Why, to be shown to a person.</param>
public sealed record Goodbye(string Explanation) : IReadableMessage<Goodbye> {
  /// <inheritdoc />
  public void Write(PacketWriter writer)
    => writer.WriteString(Explanation);

  /// <inheritdoc />
  public static Goodbye Read(ref PacketReader reader)
    => new(reader.ReadString());
}
