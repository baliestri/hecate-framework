// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Prototype.Hd2d;

/// <summary>The glass of a window.</summary>
/// <param name="House">The model that has the window.</param>
/// <param name="Place">Center of the glass, from the center of the house.</param>
/// <param name="Turn">Rotation that takes Z to the outside.</param>
/// <param name="Size">Width and height, in meters.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct Pane(Model House, Vector3 Place, Quaternion Turn, Vector2 Size);
