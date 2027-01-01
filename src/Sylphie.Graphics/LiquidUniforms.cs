// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Matches the <c>Liquid</c> buffer of Liquid.hlsl.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct LiquidUniforms {
  /// <summary>Meters after which the pattern repeats.</summary>
  private const double PERIOD = 64;

  /// <summary>Much more than any scene has.</summary>
  private const float ENDLESS = 1e30f;

  /// <summary>Takes points from the world to the screen.</summary>
  internal Matrix4x4 ViewProjection;

  /// <summary>Takes points from the screen to the world, before the division by their W.</summary>
  internal Matrix4x4 FromScreen;

  /// <summary>Where the camera is when W is one, or to which side it is when W is zero.</summary>
  internal Vector4 Eye;

  /// <summary>The clarity, the foam, its roughness, and the crests.</summary>
  internal Vector4 Look;

  /// <summary>The ripples, the shine, the emission, and how many times the image repeats in each meter.</summary>
  internal Vector4 Surface;

  /// <summary>
  ///   The pixels of each meter, the meters that the pattern and the image have gone, and the most meters that hide.
  /// </summary>
  internal Vector4 Flow;

  internal LiquidTurns Turns;

  /// <summary>Returns what every liquid of a frame has. Each one is then given with <see cref="Describe" />.</summary>
  internal static LiquidUniforms Create(RenderFrame frame, in Matrix4x4 viewProjection) {
    _ = Matrix4x4.Invert(viewProjection, out var inverse);
    _ = Matrix4x4.Invert(frame.View, out var camera);
    // Only a perspective divides by the depth. Without it, every ray has the direction of the camera.
    var hasPlace = frame.Projection.M34 != 0;
    return new LiquidUniforms {
      ViewProjection = viewProjection,
      FromScreen = inverse,
      Eye = hasPlace ? new Vector4(camera.Translation, 1) : new Vector4(camera.M31, camera.M32, camera.M33, 0),
      Turns = LiquidTurns.Create(frame.Time)
    };
  }

  internal void Describe(in Liquid liquid) {
    Look = new Vector4(liquid.Clarity, liquid.Foam, liquid.FoamRoughness, liquid.Crests);
    Surface = new Vector4(liquid.Ripples, liquid.Shine, liquid.Emission, 1 / liquid.ImageSize);
    var shift = GetShift(liquid);
    Flow = new Vector4(liquid.PixelsPerMeter, Repeat(shift, PERIOD), Repeat(shift, liquid.ImageSize),
      liquid.Thickness > 0 ? liquid.Thickness : ENDLESS);
  }

  /// <summary>Returns how far a liquid went, in whole squares when it has them.</summary>
  private static double GetShift(in Liquid liquid) {
    double squares = liquid.PixelsPerMeter;
    return squares > 0 ? Math.Floor(liquid.Shift * squares) / squares : liquid.Shift;
  }

  /// <summary>
  ///   Takes the whole periods out of a distance, which changes nothing of what is seen. The digits that a float does not
  ///   have are lost there.
  /// </summary>
  private static float Repeat(double distance, double period)
    => (float)Math.IEEERemainder(distance, period);
}
