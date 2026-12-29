// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Authentication;

/// <summary>Why the server does not let a client in, or does not keep it.</summary>
public enum RefusalReason {
  /// <summary>The password is wrong, or there is no such account. Which one is not told.</summary>
  WrongCredentials = 1,

  /// <summary>The name had too many attempts.</summary>
  Blocked = 2,

  /// <summary>The ticket does not exist, is too old, or was taken back.</summary>
  InvalidTicket = 3,

  /// <summary>The client speaks another version of the protocol.</summary>
  WrongVersion = 4,

  /// <summary>The same account signed in somewhere else.</summary>
  Replaced = 5
}
