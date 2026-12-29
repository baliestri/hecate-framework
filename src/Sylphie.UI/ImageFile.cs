// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>Image given to an <see cref="Atlas" /> and used by elements and styles.</summary>
/// <param name="Path">PNG file. A relative path starts at the folder of the program.</param>
public sealed record ImageFile(string Path);
