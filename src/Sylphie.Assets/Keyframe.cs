// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Assets;

/// <summary>Value of an animation at a moment.</summary>
/// <typeparam name="T">Type of the value, such as a position or a rotation.</typeparam>
/// <param name="Seconds">Time since the start of the animation.</param>
/// <param name="Value">Value at that time.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct Keyframe<T>(float Seconds, T Value) where T : struct;
