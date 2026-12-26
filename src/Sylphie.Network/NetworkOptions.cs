// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Network;

public sealed record NetworkOptions {
  /// <summary>Largest frame accepted from a peer, in bytes, without counting its size field.</summary>
  public int MaximumFrame { get; init; } = 16 * 1024;

  /// <summary>Messages waiting to be sent before a slow peer is disconnected.</summary>
  public int OutgoingLimit { get; init; } = 256;

  /// <summary>Events waiting to be read. When full, connections stop receiving until there is room.</summary>
  public int EventLimit { get; init; } = 1024;

  public int MaximumConnections { get; init; } = 32;

  /// <summary>Longest time without a complete message from the peer.</summary>
  public TimeSpan IdleTimeout { get; init; } = TimeSpan.FromSeconds(15);

  /// <summary>How long a client waits before connecting again.</summary>
  public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(2);
}
