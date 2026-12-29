// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.UI;

/// <summary>Part of a command, such as a key, or the sign between two of them.</summary>
/// <param name="Look">Look of the key or the button, or null for a sign.</param>
/// <param name="Text">Text, which appears when there is no symbol.</param>
/// <param name="Symbol">Drawing, or null.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct PromptPiece(Style? Look, string Text, InputSymbol? Symbol = null);
