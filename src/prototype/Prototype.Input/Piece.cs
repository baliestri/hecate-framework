// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;

namespace Prototype.Input;

/// <summary>A disc that follows the actions, without knowing which keys or buttons they have.</summary>
public sealed class Piece {
  /// <summary>How far it walks in a second, in pixels of a screen that is 1080 pixels tall.</summary>
  public const float SPEED = 300;

  /// <summary>How many times faster it runs.</summary>
  public const float RUN = 2;

  /// <summary>How much the radius changes with a step of the wheel.</summary>
  public const float GROWTH = 8;

  /// <summary>Radius of the smallest size.</summary>
  public const float MINIMUM_RADIUS = 24;

  /// <summary>Radius of the largest size.</summary>
  public const float MAXIMUM_RADIUS = 120;

  /// <summary>How many colors it has.</summary>
  public const int COLORS = 4;

  private const float IMPULSE = 700;
  private const float GRAVITY = 2000;
  private readonly static uint[] _colors = [0x5FB3E8, 0xF0A35E, 0x7FCB8A, 0xD98AC7];
  private int _color;
  private float _rise;

  /// <summary>Size of the area where it walks.</summary>
  public static Vector2 Field { get; } = new(900, 620);

  /// <summary>Place relative to the center of the field, with Y to the top.</summary>
  public Vector2 Position { get; private set; }

  /// <summary>Distance from the center to the edge.</summary>
  public float Radius { get; private set; } = 48;

  /// <summary>Distance from the ground.</summary>
  public float Height { get; private set; }

  /// <summary>Color to draw it with, as 0xRRGGBB.</summary>
  public uint Color => _colors[_color];

  /// <summary>Whether it reached the ground in this frame.</summary>
  public bool HasLanded { get; private set; }

  /// <summary>Does what the player asks for in a frame.</summary>
  public void Update(PlayerInput player, float seconds) {
    ArgumentNullException.ThrowIfNull(player);
    if (player.WasPressed(PieceActions.Paint)) { _color = (_color + 1) % COLORS; }

    // Read already counts the time of the frame in an axis, but not in a stick.
    Radius = Math.Clamp(Radius + player.Read(PieceActions.Resize) * GROWTH, MINIMUM_RADIUS, MAXIMUM_RADIUS);
    var speed = player.IsDown(PieceActions.Run) ? SPEED * RUN : SPEED;
    var place = player.WasPressed(PieceActions.Center) ? Vector2.Zero : Position;
    var limit = Field / 2 - new Vector2(Radius);
    Position = Vector2.Clamp(place + player.Read(PieceActions.Move) * speed * seconds, -limit, limit);
    Fall(player.WasPressed(PieceActions.Jump), seconds);
  }

  private void Fall(bool isJumping, float seconds) {
    HasLanded = false;
    if (Height <= 0) {
      if (!isJumping) { return; }

      _rise = IMPULSE;
    }

    Height += _rise * seconds;
    _rise -= GRAVITY * seconds;
    if (Height > 0) { return; }

    Height = 0;
    HasLanded = true;
  }
}
