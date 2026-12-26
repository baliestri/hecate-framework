// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.UI;

/// <summary>Colors of a group of buttons.</summary>
public sealed record ButtonStyle(Vector4 Fill, Vector4 HoveredFill, Vector4 SelectedFill, Vector4 Text);
