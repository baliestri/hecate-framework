// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>How much darker the places are that little light reaches, such as corners. Zero in any value turns it off.</summary>
/// <param name="Radius">How far from a point, in meters, something still makes it darker.</param>
/// <param name="Strength">How dark it gets, which can go to zero little by little.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct AmbientOcclusion(float Radius, float Strength) {
  /// <summary>The one of a new frame.</summary>
  public static AmbientOcclusion Default => new(0.6f, 1.3f);

  /// <summary>Darkens nothing and takes no time. Same as the default value of the type.</summary>
  public static AmbientOcclusion Disabled => default;

  internal bool IsEnabled => this is { Radius: > 0, Strength: > 0 };
}
