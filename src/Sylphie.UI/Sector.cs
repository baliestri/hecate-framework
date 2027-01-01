// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.UI;

/// <summary>Part of a turn outside which nothing is drawn. It starts at the top and goes clockwise.</summary>
/// <param name="Center">Point of the screen around which it turns, in pixels.</param>
/// <param name="Amount">From 0, nothing, to 1, the whole turn.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct Sector(Vector2 Center, float Amount);
