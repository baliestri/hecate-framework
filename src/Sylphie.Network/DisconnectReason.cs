// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Network;

/// <summary>Why a <see cref="Connection" /> ended.</summary>
public enum DisconnectReason {
  /// <summary>The connection is open.</summary>
  None,

  /// <summary>One of the sides closed the connection, or it was lost.</summary>
  Closed,

  /// <summary>
  ///   The peer was silent for longer than <see cref="NetworkOptions.IdleTimeout" />, or only pinged a server for that long
  ///   without a first message.
  /// </summary>
  TimedOut,

  /// <summary>The peer sent data that does not follow the protocol.</summary>
  InvalidData,

  /// <summary>The peer did not read fast enough and the queue of messages to it was full.</summary>
  SlowPeer
}
