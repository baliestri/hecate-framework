// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>A light as the shader reads it: 32 bytes, with the color without the fourth value.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct LightData {
  internal Vector4 PositionAndRadius;
  internal Vector4 Color;
}
