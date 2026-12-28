// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Network;

/// <summary>What a <see cref="NetworkClient" /> is doing.</summary>
public enum ClientState {
  /// <summary>It is trying to connect.</summary>
  Connecting,

  /// <summary>The connection is open.</summary>
  Connected,

  /// <summary>There is no connection, and the next attempt comes after <see cref="NetworkOptions.RetryDelay" />.</summary>
  Waiting
}
