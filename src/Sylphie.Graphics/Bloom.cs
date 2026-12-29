// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Glow around what is bright. A strength of zero turns it off.</summary>
/// <param name="Threshold">Value from which the largest component of a linear color glows.</param>
/// <param name="Strength">How bright the glow is, which can go to zero little by little.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct Bloom(float Threshold, float Strength) {
  /// <summary>The one of a new frame.</summary>
  public static Bloom Default => new(1.1f, 0.35f);

  /// <summary>Adds nothing and takes no time. Same as the default value of the type.</summary>
  public static Bloom Disabled => default;

  internal bool IsEnabled => Strength > 0;
}
