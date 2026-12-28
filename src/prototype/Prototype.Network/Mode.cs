// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Network;

/// <summary>What the program does.</summary>
public enum Mode {
  /// <summary>Runs a server and its clients by itself, and tells what happens.</summary>
  Tour,

  /// <summary>Keeps the counter and decides about it.</summary>
  Server,

  /// <summary>Shows the counter and asks for changes.</summary>
  Client
}
