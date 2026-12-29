// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Something to draw from back to front.</summary>
/// <param name="Distance">Distance from the camera, in the direction that it looks.</param>
/// <param name="Index">Which one it is, in the order in which they were added. It decides equal distances.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct DepthItem(float Distance, int Index);
