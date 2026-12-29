// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;

namespace Sylphie.Assets;

/// <summary>A file of the game is missing or cannot be used.</summary>
public sealed class AssetException : Exception {
  /// <inheritdoc />
  [SuppressMessage("ReSharper", "UnusedMember.Global",
    Justification = "One of the standard constructors of an exception.")]
  public AssetException() { }

  /// <inheritdoc />
  public AssetException(string message) : base(message) { }

  /// <inheritdoc />
  public AssetException(string message, Exception innerException) : base(message, innerException) { }
}
