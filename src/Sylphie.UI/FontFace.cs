// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>Font at one size, given to an <see cref="Atlas" /> and used by styles.</summary>
/// <param name="Path">TrueType file. A relative path starts at the folder of the program.</param>
/// <param name="Size">Size of a line, in pixels of a screen that is 1080 pixels tall.</param>
public sealed record FontFace(string Path, float Size);
