// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;
using Sylphie.Assets;

namespace Sylphie.Graphics;

/// <summary>
///   Size at which a scene and its effects are drawn, before they are stretched to the window. It is never larger than the
///   window, and the overlay does not follow it.
/// </summary>
[StructLayout(LayoutKind.Auto)]
public readonly record struct SceneResolution {
  private SceneResolution(float? scale, int? height, ImageFilter filter) {
    if (filter is not (ImageFilter.Linear or ImageFilter.Nearest)) {
      throw new ArgumentOutOfRangeException(nameof(filter), filter, "There is no such filter.");
    }

    Scale = scale;
    Height = height;
    Filter = filter;
  }

  /// <summary>The size of the window. Same as the default value of the type, and the one of a new frame.</summary>
  public static SceneResolution Window => default;

  /// <summary>Part of the window that was asked for, or null.</summary>
  public float? Scale { get; }

  /// <summary>Height that was asked for, in pixels, or null.</summary>
  public int? Height { get; }

  /// <summary>How the scene is stretched to the window.</summary>
  public ImageFilter Filter { get; }

  /// <summary>Asks for a part of the window.</summary>
  /// <param name="scale">Part of the width and of the height, above 0 and up to 1, which is the size of the window.</param>
  /// <param name="filter">
  ///   How it is stretched. With <see cref="ImageFilter.Nearest" />, each pixel of the scene covers a whole number of pixels
  ///   of the window, so the scene can be larger than what was asked for.
  /// </param>
  /// <exception cref="ArgumentOutOfRangeException">The scale is not in the range, or the filter does not exist.</exception>
  public static SceneResolution FromScale(float scale, ImageFilter filter = ImageFilter.Linear)
    => scale is > 0 and <= 1
      ? new SceneResolution(scale, null, filter)
      : throw new ArgumentOutOfRangeException(nameof(scale), scale, "The scale is above 0 and up to 1.");

  /// <summary>Asks for a height, whatever the one of the window, which decides the width.</summary>
  /// <param name="height">Height of the scene, in pixels. One larger than the window gives the size of the window.</param>
  /// <param name="filter">
  ///   How it is stretched. With <see cref="ImageFilter.Nearest" />, each pixel of the scene covers a whole number of pixels
  ///   of the window, so the scene can be larger than what was asked for.
  /// </param>
  /// <exception cref="ArgumentOutOfRangeException">The height is not above 0, or the filter does not exist.</exception>
  public static SceneResolution FromHeight(int height, ImageFilter filter = ImageFilter.Linear) {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
    return new SceneResolution(null, height, filter);
  }

  /// <summary>Returns the size of the scene in a window, or in a capture, of the given size.</summary>
  /// <exception cref="ArgumentOutOfRangeException">The width or the height is not above 0.</exception>
  public (int Width, int Height) GetSize(int width, int height) {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
    var area = SceneArea.Create(this, (uint)width, (uint)height);
    return ((int)area.Width, (int)area.Height);
  }
}
