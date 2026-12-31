// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;
using Sylphie.Graphics;

namespace Prototype.Hd2d;

/// <summary>The light of the day and the one of the night.</summary>
public static class Daylight {
  private const uint LAMP = 0xFFB45A;
  private const uint FIRE = 0xFF9E48;
  private const uint ALTAR = 0xA48CFF;

  /// <summary>Unit vector from the village to the sun, or to the moon.</summary>
  private readonly static Vector3 _sun = Vector3.Normalize(new Vector3(-0.35f, 0.9f, 0.65f));

  private readonly static Light _day = new(new Vector3(0.96f, 0.85f, 0.68f), new Vector3(0.34f, 0.37f, 0.46f),
    new Vector3(0.22f, 0.19f, 0.16f));

  private readonly static Light _rainyDay = new(new Vector3(0.16f, 0.17f, 0.2f), new Vector3(0.34f, 0.39f, 0.48f),
    new Vector3(0.2f, 0.22f, 0.24f));

  private readonly static Light _night = new(new Vector3(0.1f, 0.14f, 0.26f), new Vector3(0.07f, 0.09f, 0.18f),
    new Vector3(0.03f, 0.03f, 0.06f));

  private readonly static Light _rainyNight = new(new Vector3(0.03f, 0.04f, 0.08f), new Vector3(0.07f, 0.09f, 0.17f),
    new Vector3(0.03f, 0.03f, 0.06f));

  /// <summary>Lights a frame, without the houses.</summary>
  /// <param name="frame">Frame to light.</param>
  /// <param name="isNight">Whether it is night.</param>
  /// <param name="rain">How much the clouds of the rain cover the sky, from 0 to 1.</param>
  /// <param name="time">Seconds since the start, which move the light of the fire and the one of the altar.</param>
  public static void Fill(RenderFrame frame, bool isNight, float rain, float time) {
    ArgumentNullException.ThrowIfNull(frame);
    frame.SunDirection = _sun;
    var (clear, cloudy) = isNight ? (_night, _rainyNight) : (_day, _rainyDay);
    (frame.SunColor, frame.AmbientSky, frame.AmbientGround) = (Vector3.Lerp(clear.Sun, cloudy.Sun, rain),
      Vector3.Lerp(clear.Sky, cloudy.Sky, rain), Vector3.Lerp(clear.Ground, cloudy.Ground, rain));
    if (!isNight) { return; }

    foreach (var lamp in Village.Lamps) AddLight(frame, new Vector3(lamp.X, 2, lamp.Y), LAMP, 3, 6);

    AddLight(frame, new Vector3(Village.Fire.X, 0.9f, Village.Fire.Y), FIRE, 2.1f * GetFlicker(time), 6);
    AddLight(frame, new Vector3(Village.Altar.X, 2.2f, Village.Altar.Y), ALTAR,
      1.6f + 0.3f * MathF.Sin(time * 1.3f), 4);
  }

  /// <summary>Returns how strong the light of the fire is, around 1. It never repeats at the same pace.</summary>
  private static float GetFlicker(float time)
    => 1 + 0.07f * MathF.Sin(time * 7.3f) + 0.05f * MathF.Sin(time * 12.7f + 1) + 0.03f * MathF.Sin(time * 23.1f + 2);

  /// <summary>
  ///   Adds the light inside of a house at night, which goes through what is left of the walls when it vanishes.
  /// </summary>
  public static void AddHouse(RenderFrame frame, Vector3 place, float opacity) {
    ArgumentNullException.ThrowIfNull(frame);
    AddLight(frame, place + new Vector3(0, 1.7f, 0), LAMP, 7 * opacity * opacity, 3.4f);
  }

  private static void AddLight(RenderFrame frame, Vector3 position, uint rgb, float strength, float radius) {
    var color = LinearColor.FromRgb(rgb);
    frame.AddLight(new PointLight(position, radius, new Vector3(color.X, color.Y, color.Z) * strength));
  }

  /// <summary>Colors of the sun, or of the moon, and of the light that comes from the sky and from the ground.</summary>
  private sealed record Light(Vector3 Sun, Vector3 Sky, Vector3 Ground);
}
