// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;

namespace Prototype.Loading;

/// <summary>Where each part of <c>loading.png</c> is, in pixels, as <c>build_image.py</c> writes it.</summary>
internal static class LoadingImage {
  /// <summary>The head of the logo.</summary>
  public static Rectangle Head { get; } = new(0, 12, 768, 776);

  /// <summary>The name of the framework.</summary>
  public static Rectangle Name { get; } = new(0, 792, 768, 152);

  /// <summary>Size of the image.</summary>
  public static Size Size { get; } = new(768, 944);
}
