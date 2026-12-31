// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;
using Sylphie.Graphics;

namespace Prototype.Hd2d;

/// <summary>The light of the day and the one of the night.</summary>
public static class Daylight {
  private const uint LAMP = 0xFFB45A;

  /// <summary>Unit vector from the village to the sun, or to the moon.</summary>
  private readonly static Vector3 _sun = Vector3.Normalize(new Vector3(-0.35f, 0.9f, 0.65f));

  /// <summary>Lights a frame, without the houses.</summary>
  public static void Fill(RenderFrame frame, bool isNight) {
    ArgumentNullException.ThrowIfNull(frame);
    frame.SunDirection = _sun;
    (frame.SunColor, frame.AmbientSky, frame.AmbientGround) = isNight
      ? (new Vector3(0.1f, 0.14f, 0.26f), new Vector3(0.07f, 0.09f, 0.18f), new Vector3(0.03f, 0.03f, 0.06f))
      : (new Vector3(0.96f, 0.85f, 0.68f), new Vector3(0.34f, 0.37f, 0.46f), new Vector3(0.22f, 0.19f, 0.16f));
    if (!isNight) { return; }

    foreach (var lamp in Village.Lamps) AddLight(frame, new Vector3(lamp.X, 2, lamp.Y), 3, 6);

    AddLight(frame, new Vector3(Village.Fire.X, 0.8f, Village.Fire.Y), 2.6f, 6);
  }

  /// <summary>
  ///   Adds the light inside of a house at night, which goes through what is left of the walls when it vanishes.
  /// </summary>
  public static void AddHouse(RenderFrame frame, Vector3 place, float opacity) {
    ArgumentNullException.ThrowIfNull(frame);
    AddLight(frame, place + new Vector3(0, 1.7f, 0), 7 * opacity * opacity, 3.4f);
  }

  private static void AddLight(RenderFrame frame, Vector3 position, float strength, float radius) {
    var color = LinearColor.FromRgb(LAMP);
    frame.AddLight(new PointLight(position, radius, new Vector3(color.X, color.Y, color.Z) * strength));
  }
}
