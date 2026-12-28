// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.CompilerServices;

namespace Sylphie.Audio;

/// <summary>Checks volumes, which go from 0 to 1.</summary>
internal static class Volume {
  internal static float Check(float volume, [CallerArgumentExpression(nameof(volume))] string? name = null)
    => volume is >= 0 and <= 1
      ? volume
      : throw new ArgumentOutOfRangeException(name, volume, "A volume goes from 0 to 1.");
}
