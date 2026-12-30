// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Prototype.Effects;

/// <summary>Color tables that were asked for on the command line.</summary>
/// <param name="First">Name in <see cref="Looks.Names" />, or path of a file.</param>
/// <param name="Second">The same for the one that it is mixed with, or null.</param>
/// <param name="Blend">How much of the second one there is, from 0 to 1.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct TableChoice(string First, string? Second = null, float Blend = 0);
