// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;

namespace Sylphie.Network;

/// <summary>Limits of a server or a client.</summary>
public sealed record NetworkOptions {
  /// <summary>Largest frame that is sent or accepted, in bytes: the type of the message and its content.</summary>
  public int MaximumFrame { get; init; } = 16 * 1024;

  /// <summary>Messages waiting to be sent before a slow peer is disconnected.</summary>
  public int OutgoingLimit { get; init; } = 256;

  /// <summary>Events waiting to be read. When full, connections stop receiving until there is room.</summary>
  [SuppressMessage("ReSharper", "AutoPropertyCanBeMadeGetOnly.Global",
    Justification = "A limit that whoever creates a server or a client can change.")]
  public int EventLimit { get; init; } = 1024;

  /// <summary>Connections that a server keeps open at the same time. Others are closed at once.</summary>
  public int MaximumConnections { get; init; } = 32;

  /// <summary>
  ///   Longest time without a complete message or ping from the peer. In a server, pings only count after the first
  ///   message.
  /// </summary>
  public TimeSpan IdleTimeout { get; init; } = TimeSpan.FromSeconds(15);

  /// <summary>
  ///   Time between two pings of a client, or <see cref="Timeout.InfiniteTimeSpan" /> for none. It must be shorter than
  ///   the <see cref="IdleTimeout" /> of both sides.
  /// </summary>
  public TimeSpan PingInterval { get; init; } = TimeSpan.FromSeconds(5);

  /// <summary>How long a client waits before connecting again.</summary>
  public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(2);

  /// <summary>Longest time that a server waits for who connected to ask for a WebSocket.</summary>
  public TimeSpan HandshakeTimeout { get; init; } = TimeSpan.FromSeconds(5);

  /// <summary>Longest time of one attempt of a client to connect.</summary>
  public TimeSpan ConnectTimeout { get; init; } = TimeSpan.FromSeconds(10);

  /// <summary>Measures <see cref="IdleTimeout" /> and <see cref="PingInterval" />.</summary>
  internal TimeProvider Time { get; init; } = TimeProvider.System;
}
