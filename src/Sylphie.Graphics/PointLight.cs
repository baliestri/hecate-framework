// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

[StructLayout(LayoutKind.Sequential)]
public readonly record struct PointLight(Vector3 Position, float Radius, Vector3 Color);
