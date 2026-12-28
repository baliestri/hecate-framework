// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Input;

/// <summary>What the <see cref="PromptGallery" /> shows.</summary>
public enum GalleryPage {
  /// <summary>Every key, button, and stick.</summary>
  Catalog,

  /// <summary>Commands as a game shows them.</summary>
  Examples,

  /// <summary>Commands over different colors.</summary>
  Backgrounds,

  /// <summary>Some of each kind, from the smallest to the largest.</summary>
  Sizes
}
