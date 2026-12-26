// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Network;

/// <summary>Something that can be sent through a <see cref="Connection" />.</summary>
public interface IMessage {
  void Write(PacketWriter writer);
}
