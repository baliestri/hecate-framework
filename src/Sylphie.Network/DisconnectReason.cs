// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Network;

public enum DisconnectReason {
  None,

  /// <summary>One of the sides closed the connection, or it was lost.</summary>
  Closed,
  TimedOut,
  InvalidData,
  SlowPeer
}
