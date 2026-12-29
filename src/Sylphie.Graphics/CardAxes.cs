// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Unit vectors along the width and the height of a rectangle in the world.</summary>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct CardAxes(Vector3 Right, Vector3 Up) {
  /// <summary>Below this, squared, a direction is only what rounding left.</summary>
  private const float SMALLEST = 1e-8f;

  /// <summary>Returns the axes of the screen, in the world.</summary>
  internal static CardAxes OfScreen(in Matrix4x4 view)
    => new(new Vector3(view.M11, view.M21, view.M31), new Vector3(view.M12, view.M22, view.M32));

  /// <summary>
  ///   Returns the axes of what stands and faces the screen. From above, the right of the screen is still horizontal. It
  ///   is only vertical when the camera lies on its side, and then what stands is turned to where the camera is.
  /// </summary>
  internal static CardAxes Stand(in CardAxes screen) {
    var right = screen.Right with { Y = 0 };
    if (right.LengthSquared() < SMALLEST) {
      right = Vector3.Cross(Vector3.UnitY, Vector3.Cross(screen.Right, screen.Up));
    }

    return new CardAxes(Normalize(right, Vector3.UnitX), Vector3.UnitY);
  }

  /// <summary>Returns the axes of what stands and faces the sun. Right under it, any direction gives the same line.</summary>
  /// <param name="sun">Vector from the scene to the sun.</param>
  internal static CardAxes TurnToSun(Vector3 sun)
    => new(Normalize(Vector3.Cross(Vector3.UnitY, sun), Vector3.UnitX), Vector3.UnitY);

  /// <summary>Returns the axes of a rectangle with an orientation of its own.</summary>
  internal static CardAxes Turn(Quaternion orientation) {
    var turn = Quaternion.Normalize(orientation);
    return new CardAxes(Vector3.Transform(Vector3.UnitX, turn), Vector3.Transform(Vector3.UnitY, turn));
  }

  private static Vector3 Normalize(Vector3 vector, Vector3 fallback)
    => vector.LengthSquared() < SMALLEST ? fallback : Vector3.Normalize(vector);
}
