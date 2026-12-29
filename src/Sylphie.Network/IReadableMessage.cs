// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Network;

/// <summary>Message that a <see cref="MessageCatalog" /> can read back.</summary>
/// <typeparam name="TSelf">The type that implements the interface.</typeparam>
public interface IReadableMessage<out TSelf> : IMessage where TSelf : IReadableMessage<TSelf> {
  /// <summary>Reads what <see cref="IMessage.Write" /> wrote, in the same order.</summary>
  /// <exception cref="ProtocolException">The data makes no sense.</exception>
  abstract static TSelf Read(ref PacketReader reader);
}
