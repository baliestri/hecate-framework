// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Matches the <c>Liquid</c> buffer of Liquid.hlsl.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct LiquidUniforms {
  /// <summary>Gives the height of a point of the screen, by a product with it, before the division by the weight.</summary>
  internal Vector4 Height;

  /// <summary>Gives the weight of a point of the screen, by a product with it.</summary>
  internal Vector4 Weight;

  /// <summary>The clarity in X.</summary>
  internal Vector4 Look;

  internal static LiquidUniforms Create(in Matrix4x4 viewProjection, in Liquid liquid) {
    _ = Matrix4x4.Invert(viewProjection, out var inverse);
    return new LiquidUniforms {
      Height = new Vector4(inverse.M12, inverse.M22, inverse.M32, inverse.M42),
      Weight = new Vector4(inverse.M14, inverse.M24, inverse.M34, inverse.M44),
      Look = new Vector4(liquid.Clarity, 0, 0, 0)
    };
  }
}
