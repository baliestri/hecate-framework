// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;
using Sylphie.Graphics;

namespace Prototype.Images;

/// <summary>Where the light of the sky comes from, and whether it is day.</summary>
/// <param name="Direction">Degrees around the scene, from +Z to +X.</param>
/// <param name="Height">Degrees above the ground, up to 90.</param>
/// <param name="IsNight">Whether the light is the weak one of the moon.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct Sunlight(float Direction, float Height, bool IsNight = false) {
  /// <summary>Lowest <see cref="Height" />.</summary>
  public const float MINIMUM_HEIGHT = 5;

  /// <summary>Unit vector from the scene to the light.</summary>
  public Vector3 Vector {
    get
    {
      var (sine, cosine) = MathF.SinCos(float.DegreesToRadians(Direction));
      var (up, along) = MathF.SinCos(float.DegreesToRadians(Height));
      return new Vector3(sine * along, up, cosine * along);
    }
  }

  /// <summary>Moves it by the given degrees, without going below the ground or over the top.</summary>
  public Sunlight Move(float direction, float height)
    => this with {
      Direction = (Direction + direction + 360) % 360, Height = Math.Clamp(Height + height, MINIMUM_HEIGHT, 90)
    };

  /// <summary>Lights a frame.</summary>
  public void Fill(RenderFrame frame) {
    ArgumentNullException.ThrowIfNull(frame);
    frame.SunDirection = Vector;
    (frame.SunColor, frame.AmbientSky, frame.AmbientGround) = IsNight
      ? (new Vector3(0.09f, 0.13f, 0.24f), new Vector3(0.06f, 0.08f, 0.16f), new Vector3(0.03f, 0.03f, 0.05f))
      : (new Vector3(1.6f, 1.3f, 1), new Vector3(0.42f, 0.45f, 0.58f), new Vector3(0.3f, 0.23f, 0.18f));
  }
}
