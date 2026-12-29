// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Prototype.Scene;

/// <summary>What the systems need to know about a frame.</summary>
/// <param name="Ground">Where the pointer meets the ground, or null when it is not over the scene.</param>
/// <param name="Seconds">Time since the previous frame.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct Touch(Vector3? Ground, float Seconds);
