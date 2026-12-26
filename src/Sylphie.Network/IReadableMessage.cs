// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Network;

/// <summary>Message that a <see cref="MessageCatalog" /> can read back.</summary>
public interface IReadableMessage<out TSelf> : IMessage where TSelf : IReadableMessage<TSelf> {
  abstract static TSelf Read(ref PacketReader reader);
}
