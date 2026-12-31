// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;

namespace Prototype.Hd2d;

/// <summary>The character that the player moves.</summary>
/// <param name="place">Where they start, as X and Z.</param>
/// <param name="facing">Where they look at first, in radians, as in <see cref="Views" />.</param>
public sealed class Walker(Vector2 place, float facing) {
  /// <summary>Radius of the circle that nothing enters, in meters.</summary>
  public const float RADIUS = 0.35f;

  /// <summary>Meters in each second.</summary>
  public const float SPEED = 2.4f;

  /// <summary>Speed of the legs of who moves very slowly, as a part of the one of the whole walk.</summary>
  public const float SLOWEST_STEP = 0.4f;

  /// <summary>Who moves less than this, in meters in each second, stands.</summary>
  private const float STILL = 0.05f;

  /// <summary>Center of the character on the ground, as X and Z.</summary>
  public Vector2 Place { get; private set; } = place;

  /// <summary>Point between the feet.</summary>
  public Vector3 Feet => new(Place.X, 0, Place.Y);

  /// <summary>Where they look, in radians. It belongs to the world, so it does not change with the camera.</summary>
  public float Facing { get; private set; } = facing;

  /// <summary>Whether they are going somewhere. Who pushes a wall is not.</summary>
  public bool IsWalking { get; private set; }

  /// <summary>
  ///   Seconds since they started to walk, or to stand. They pass slowly for who walks slowly, and a turn does not
  ///   start them again.
  /// </summary>
  public float Time { get; private set; }

  /// <summary>Moves the character.</summary>
  /// <param name="stick">Where the player points to on the screen, with X to the right and Y to the top.</param>
  /// <param name="camera">Camera that sees them.</param>
  /// <param name="obstacles">What can stop them.</param>
  /// <param name="seconds">Time since the previous frame.</param>
  public void Update(Vector2 stick, ICamera camera, ReadOnlySpan<Obstacle> obstacles, float seconds) {
    ArgumentNullException.ThrowIfNull(camera);
    var before = Place;
    if (stick != Vector2.Zero) { Move(stick, camera, obstacles, seconds); }

    // The legs follow the body: who pushes a wall stands, and who slides along it takes slow steps.
    var speed = seconds > 0 ? Vector2.Distance(before, Place) / seconds : 0;
    var isWalking = speed > STILL;
    var rate = isWalking ? MathF.Max(speed / SPEED, SLOWEST_STEP) : 1;
    Time = isWalking == IsWalking ? Time + seconds * rate : 0;
    IsWalking = isWalking;
  }

  private void Move(Vector2 stick, ICamera camera, ReadOnlySpan<Obstacle> obstacles, float seconds) {
    if (stick.LengthSquared() > 1) { stick = Vector2.Normalize(stick); }

    var right = new Vector2(camera.Right.X, camera.Right.Z);
    var away = -Vector2.Normalize(new Vector2(camera.Direction.X, camera.Direction.Z));
    var move = right * stick.X + away * stick.Y;
    Facing = MathF.Atan2(move.X, move.Y);
    Place = Obstacle.Slide(obstacles, Place, move * (SPEED * seconds), RADIUS);
  }
}
