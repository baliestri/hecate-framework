// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;

namespace Sylphie.Platform;

public sealed class SdlException : Exception {
  public SdlException() { }

  public SdlException(string message) : base(message) { }

  public SdlException(string message, Exception innerException) : base(message, innerException) { }

  /// <summary>Describes the last SDL error of this thread. Call right after the operation fails.</summary>
  public static SdlException FromLastError(string operation)
    => new($"{operation}: {SDL3.SDL_GetError()}");
}
