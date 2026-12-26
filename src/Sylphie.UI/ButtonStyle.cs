// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.UI;

/// <summary>Colors of a group of buttons.</summary>
/// <param name="Fill">Background of a button.</param>
/// <param name="HoveredFill">Background of the button under the pointer.</param>
/// <param name="SelectedFill">Background of the selected button.</param>
/// <param name="Text">Color of the labels.</param>
public sealed record ButtonStyle(Vector4 Fill, Vector4 HoveredFill, Vector4 SelectedFill, Vector4 Text);
