// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Audio;
using Sylphie.Engine;
using Sylphie.Input;

namespace Prototype.Audio;

/// <summary>A floor seen from above, with the listener at the center and a disc that makes sounds.</summary>
public sealed class Floor {
  /// <summary>Meters from the center to the edge.</summary>
  public const float LIMIT = 10;

  /// <summary>Meters that the disc moves in a second.</summary>
  public const float SPEED = 6;

  private readonly OrbitCamera _camera = new();

  /// <summary>Puts the disc at the right.</summary>
  public Floor()
    => Place(new Vector2(3, 1));

  /// <summary>Where the disc is, in the scene.</summary>
  public Vector3 Disc { get; private set; }

  /// <summary>Who hears the sounds: the center of the floor, with the right of the screen.</summary>
  public AudioListener Listener => new(_camera.Target, _camera.Right);

  /// <summary>Direction of the top of the screen, along the ground.</summary>
  private Vector3 Ahead => Vector3.Cross(Vector3.UnitY, _camera.Right);

  /// <summary>Moves the disc and turns the camera, as the player asks for.</summary>
  public void Update(PlayerInput player, float seconds) {
    ArgumentNullException.ThrowIfNull(player);
    if (player.WasPressed(ShowcaseActions.TurnLeft)) { _camera.Turn(-1); }

    if (player.WasPressed(ShowcaseActions.TurnRight)) { _camera.Turn(1); }

    _camera.Update(seconds);
    var move = player.Read(ShowcaseActions.Move) * SPEED * seconds;
    if (move != Vector2.Zero) { Place(GetPlace(Disc) + move); }
  }

  /// <summary>Moves the disc to a place of the screen, or to the closest one on the floor.</summary>
  /// <param name="place">Meters from the center to the right and to the top of the screen.</param>
  public void Place(Vector2 place) {
    var length = place.Length();
    if (length > LIMIT) { place *= LIMIT / length; }

    Disc = _camera.Target + _camera.Right * place.X + Ahead * place.Y;
  }

  /// <summary>Returns where a point of the scene is on the screen, in the same units as <see cref="Place" />.</summary>
  public Vector2 GetPlace(Vector3 point)
    => new(Vector3.Dot(point - _camera.Target, _camera.Right), Vector3.Dot(point - _camera.Target, Ahead));
}
