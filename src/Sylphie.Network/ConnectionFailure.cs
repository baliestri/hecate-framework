// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Network;

/// <summary>Why a <see cref="NetworkClient" /> could not connect.</summary>
public enum ConnectionFailure {
  /// <summary>The last attempt succeeded, or none has ended yet.</summary>
  None,

  /// <summary>The name does not exist, or nobody answered in time.</summary>
  Unreachable,

  /// <summary>The encryption could not start, such as with a certificate that expired or is of another name.</summary>
  Untrusted,

  /// <summary>Something is there, but it did not open a WebSocket, such as a server that is full.</summary>
  Refused
}
