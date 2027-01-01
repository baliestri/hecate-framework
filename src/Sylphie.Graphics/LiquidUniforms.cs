// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Matches the <c>Liquid</c> buffer of Liquid.hlsl.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct LiquidUniforms {
  /// <summary>Takes points from the world to the screen.</summary>
  internal Matrix4x4 ViewProjection;

  /// <summary>Gives the height of a point of the screen, by a product with it, before the division by the weight.</summary>
  internal Vector4 Height;

  /// <summary>Gives the weight of a point of the screen, by a product with it.</summary>
  internal Vector4 Weight;

  /// <summary>Where the camera is when W is one, or to which side it is when W is zero.</summary>
  internal Vector4 Eye;

  /// <summary>The clarity, the foam, its roughness, and the crests.</summary>
  internal Vector4 Look;

  /// <summary>The ripples, the shine, the emission, and how many times the image repeats in each meter.</summary>
  internal Vector4 Surface;

  /// <summary>The pixels of each meter in X.</summary>
  internal Vector4 Pixels;

  internal LiquidTurns Turns;

  /// <summary>Returns what every liquid of a frame has. Each one is then given with <see cref="Describe" />.</summary>
  internal static LiquidUniforms Create(RenderFrame frame, in Matrix4x4 viewProjection) {
    _ = Matrix4x4.Invert(viewProjection, out var inverse);
    _ = Matrix4x4.Invert(frame.View, out var camera);
    // Only a perspective divides by the depth. Without it, every ray has the direction of the camera.
    var hasPlace = frame.Projection.M34 != 0;
    return new LiquidUniforms {
      ViewProjection = viewProjection,
      Height = new Vector4(inverse.M12, inverse.M22, inverse.M32, inverse.M42),
      Weight = new Vector4(inverse.M14, inverse.M24, inverse.M34, inverse.M44),
      Eye = hasPlace ? new Vector4(camera.Translation, 1) : new Vector4(camera.M31, camera.M32, camera.M33, 0),
      Turns = LiquidTurns.Create(frame.Time)
    };
  }

  internal void Describe(in Liquid liquid) {
    Look = new Vector4(liquid.Clarity, liquid.Foam, liquid.FoamRoughness, liquid.Crests);
    Surface = new Vector4(liquid.Ripples, liquid.Shine, liquid.Emission, 1 / liquid.ImageSize);
    Pixels = new Vector4(liquid.PixelsPerMeter, 0, 0, 0);
  }
}
