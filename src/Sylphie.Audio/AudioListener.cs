// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.Audio;

/// <summary>Who hears the sounds that have a position. It does not change: create another one when it moves.</summary>
public sealed class AudioListener {
  /// <summary>Creates a listener.</summary>
  /// <param name="position">
  ///   Where the sounds are heard in full. With a camera that is far from the scene, use the point that it looks at.
  /// </param>
  /// <param name="right">Direction of the right of the screen, of any length but zero.</param>
  /// <exception cref="ArgumentOutOfRangeException">A coordinate is not a number, or there is no direction.</exception>
  public AudioListener(Vector3 position, Vector3 right) {
    Position = Place.Check(position);
    Right = Vector3.Normalize(Place.Check(right));
    if (!float.IsFinite(Right.X)) { throw new ArgumentOutOfRangeException(nameof(right), right, "It has no length."); }
  }

  /// <summary>Where the sounds are heard in full, in meters.</summary>
  public Vector3 Position { get; }

  /// <summary>Unit vector that points to the right of the screen.</summary>
  public Vector3 Right { get; }

  /// <summary>Returns how much of a sound arrives, from 1 at the listener to 0 at the radius.</summary>
  internal float GetVolume(Vector3 position, float radius) {
    var near = 1 - Vector3.Distance(Position, position) / radius;
    // To the ear, a volume that falls in a straight line stays the same for long and then ends at once.
    return near > 0 ? near * near : 0;
  }

  /// <summary>Returns how much of what arrives goes to each side. The nearer one receives everything.</summary>
  internal (float Left, float Right) GetSides(Vector3 position, float radius) {
    var side = Vector3.Dot(position - Position, Right) / radius;
    return (Math.Clamp(1 - side, 0, 1), Math.Clamp(1 + side, 0, 1));
  }
}
