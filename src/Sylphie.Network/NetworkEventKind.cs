// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Network;

/// <summary>Kinds of <see cref="NetworkEvent" />.</summary>
public enum NetworkEventKind {
  /// <summary>The connection opened.</summary>
  Connected,

  /// <summary>A message arrived.</summary>
  Message,

  /// <summary>The connection ended, and <see cref="Connection.Reason" /> tells why.</summary>
  Disconnected
}
