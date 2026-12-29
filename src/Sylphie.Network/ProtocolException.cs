// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;

namespace Sylphie.Network;

/// <summary>The peer sent data that does not follow the protocol.</summary>
public sealed class ProtocolException : Exception {
  /// <inheritdoc />
  [SuppressMessage("ReSharper", "UnusedMember.Global",
    Justification = "One of the standard constructors of an exception.")]
  public ProtocolException() { }

  /// <inheritdoc />
  public ProtocolException(string message) : base(message) { }

  /// <inheritdoc />
  public ProtocolException(string message, Exception innerException) : base(message, innerException) { }
}
