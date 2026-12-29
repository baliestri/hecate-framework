// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>Keys that appear together on a <see cref="VirtualKeyboard" />.</summary>
/// <param name="Name">Text of the button that shows the page.</param>
/// <param name="Rows">Characters from top to bottom. Each one is a key.</param>
public sealed record KeyboardPage(string Name, params IReadOnlyList<string> Rows);
