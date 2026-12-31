// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Hd2d;

/// <summary>Chooses the drawing of a character from where they look and from where the camera is.</summary>
/// <remarks>
///   Angles are in radians around the Y axis, as the ones of the camera: zero looks to +Z, and a quarter of a turn
///   looks to +X.
/// </remarks>
public static class Views {
  /// <summary>Directions that a character can look to, seen from the camera.</summary>
  private const int COUNT = 8;

  private const float EIGHTH = MathF.Tau / COUNT;

  /// <summary>
  ///   Returns the direction that the camera sees, from 0, which looks at it, and around to the right of the screen.
  /// </summary>
  /// <param name="facing">Where the character looks.</param>
  /// <param name="yaw">Angle of the camera.</param>
  /// <param name="current">
  ///   Direction shown until now, or null. It stays until the angle is clearly out of it, so that the drawing does not
  ///   change back and forth.
  /// </param>
  public static int GetDirection(float facing, float yaw, int? current = null) {
    // How far out of a direction the angle goes before it changes, over half of the direction.
    const float MARGIN = 0.12f;
    var turns = (facing - yaw) / EIGHTH;
    if (current is { } shown &&
        MathF.Abs(MathF.IEEERemainder(turns - shown, COUNT)) <= 0.5f + MARGIN) { return shown; }

    var nearest = (int)MathF.Round(turns) % COUNT;
    return nearest < 0 ? nearest + COUNT : nearest;
  }

  /// <summary>Returns the drawing of a direction, and whether it is seen in a mirror.</summary>
  public static (View View, bool IsMirrored) GetView(int direction)
    => direction <= (int)View.Back ? ((View)direction, false) : ((View)(COUNT - direction), true);
}
