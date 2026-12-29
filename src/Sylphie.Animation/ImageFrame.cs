// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Runtime.InteropServices;

namespace Sylphie.Animation;

/// <summary>One picture of a <see cref="FrameClip" />.</summary>
/// <param name="Source">Part of the image to show, from (0, 0) at the top left to (1, 1) at the bottom right.</param>
/// <param name="Seconds">How long it stays.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct ImageFrame(RectangleF Source, float Seconds);
