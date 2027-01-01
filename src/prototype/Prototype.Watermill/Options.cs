// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Collections.Immutable;
using System.Globalization;
using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Prototype.Watermill;

/// <summary>What the command line asks for: the shot, the light, and the effects.</summary>
internal sealed record Options {
  /// <summary>Farthest plane, in meters after the target. A close one gives the shadows more detail.</summary>
  private const float DEPTH = 48;

  private readonly static ImmutableHashSet<string> _everyEffect =
    ["occlusion", "bloom", "air", "fog", "focus", "colors"];

  public int Width { get; private init; } = 1920;
  public int Height { get; private init; } = 1080;

  /// <summary>Whether what is far looks smaller.</summary>
  public bool HasPerspective { get; init; } = true;

  /// <summary>Point at the center of the screen, which is also what is in focus.</summary>
  public Vector3 Target { get; private init; } = new(0.6f, 1.9f, 0);

  /// <summary>Degrees around the target. Without any, the camera is at +Z.</summary>
  private float Yaw { get; init; }

  /// <summary>Degrees between the ground and the direction to the camera.</summary>
  private float Elevation { get; init; } = 19;

  /// <summary>Degrees between the bottom and the top of the screen.</summary>
  private float FieldOfView { get; init; } = 22;

  /// <summary>Meters from the bottom to the top of the screen, at the target.</summary>
  private float ViewHeight { get; init; } = 14;

  /// <summary>Directory with other images for the models, such as the ones with another density, or null.</summary>
  public string? Images { get; private init; }

  public ImmutableHashSet<string> Effects { get; init; } = _everyEffect;
  public bool HasCanopy { get; init; } = true;
  public bool HasMotes { get; init; } = true;

  /// <summary>Whether the water has reflections, lights, and drops, or nothing.</summary>
  public bool HasWater { get; init; } = true;

  /// <summary>Degrees of the sun: around, from +Z to +X, and over the ground.</summary>
  public Vector2 Sun { get; private init; } = new(-60, 50);

  public float SunStrength { get; private init; } = 4.6f;
  public float Ambient { get; private init; } = 0.065f;
  public float Air { get; private init; } = 0.002f;

  /// <summary>Density of the air in front of the door, which shows the beam there, at its center.</summary>
  public float Beam { get; private init; } = 0.01f;

  /// <summary>Meters that are sharp to each side of the focus, and how much the blur grows after them.</summary>
  public Vector2 Focus { get; private init; } = new(5, 0.16f);

  /// <summary>Meters from the target to what is in focus, away from the camera.</summary>
  private float FocusOffset { get; init; } = 2;

  private Vector2 Bloom { get; init; } = new(1.2f, 0.4f);
  private float Exposure { get; init; }
  public string? Capture { get; private init; }
  public float Time { get; private init; } = 3;

  public Vector3 SunDirection {
    get
    {
      var (side, front) = MathF.SinCos(float.DegreesToRadians(Sun.X));
      var (up, across) = MathF.SinCos(float.DegreesToRadians(Sun.Y));
      return new Vector3(across * side, up, across * front);
    }
  }

  /// <exception cref="FormatException">An option is unknown, or its value is not valid.</exception>
  public static Options Parse(ReadOnlySpan<string> arguments) {
    if (arguments.Length % 2 != 0) { throw new FormatException($"{arguments[^1]}: it needs a value."); }

    var options = new Options();
    for (var index = 0; index < arguments.Length; index += 2)
      options = options.With(arguments[index], arguments[index + 1]);

    return options;
  }

  private Options With(string name, string value)
    => name switch {
      "--size" when ReadNumbers(name, value, 2) is [>= 1, >= 1] size
        => this with { Width = (int)size[0], Height = (int)size[1] },
      "--camera" => this with { HasPerspective = ReadChoice(name, value, "perspective", "orthographic") },
      "--target" when ReadNumbers(name, value, 3) is var place
        => this with { Target = new Vector3(place[0], place[1], place[2]) },
      "--yaw" => this with { Yaw = ReadNumber(name, value, -360, 360) },
      "--elevation" => this with { Elevation = ReadNumber(name, value, 10, 80) },
      "--fov" => this with { FieldOfView = ReadNumber(name, value, 10, 60) },
      "--height" => this with {
        ViewHeight = ReadNumber(name, value, OrbitCamera.MINIMUM_HEIGHT, OrbitCamera.MAXIMUM_HEIGHT)
      },
      "--images" => this with { Images = value },
      "--effects" => this with { Effects = ReadEffects(value) },
      "--canopy" => this with { HasCanopy = ReadChoice(name, value, "on", "off") },
      "--motes" => this with { HasMotes = ReadChoice(name, value, "on", "off") },
      "--water" => this with { HasWater = ReadChoice(name, value, "on", "off") },
      "--sun" => this with { Sun = ReadPair(name, value) },
      "--sunlight" => this with { SunStrength = ReadNumber(name, value) },
      "--ambient" => this with { Ambient = ReadNumber(name, value) },
      "--air" => this with { Air = ReadNumber(name, value) },
      "--beam" => this with { Beam = ReadNumber(name, value) },
      "--focus" => this with { Focus = ReadPair(name, value) },
      "--focus-offset" => this with { FocusOffset = ReadNumber(name, value) },
      "--bloom" => this with { Bloom = ReadPair(name, value) },
      "--exposure" => this with { Exposure = ReadNumber(name, value) },
      "--capture" => this with { Capture = value },
      "--time" => this with { Time = ReadNumber(name, value) },
      "--size" => throw new FormatException($"{name}: '{value}' is not a size, such as 1920x1080."),
      var _ => throw new FormatException($"{name}: unknown option.")
    };

  private static float ReadNumber(string name, string value)
    => ReadNumbers(name, value, 1)[0];

  private static float ReadNumber(string name, string value, float least, float most)
    => ReadNumber(name, value) is var number && number >= least && number <= most
      ? number
      : throw new FormatException($"{name}: '{value}' should be from {least} to {most}.");

  private static Vector2 ReadPair(string name, string value)
    => ReadNumbers(name, value, 2) is var pair ? new Vector2(pair[0], pair[1]) : default;

  private static float[] ReadNumbers(string name, string value, int count) {
    var parts = value.Split(',', 'x');
    var numbers = new float[count];
    for (var index = 0; index < count; index++)
      if (parts.Length != count ||
          !float.TryParse(parts[index], NumberStyles.Float, CultureInfo.InvariantCulture, out numbers[index]) ||
          !float.IsFinite(numbers[index])) {
        throw new FormatException($"{name}: '{value}' should be {count} number(s).");
      }

    return numbers;
  }

  private static bool ReadChoice(string name, string value, string yes, string no)
    => string.Equals(value, yes, StringComparison.Ordinal) || (string.Equals(value, no, StringComparison.Ordinal)
      ? false
      : throw new FormatException($"{name}: '{value}' should be {yes} or {no}."));

  private static ImmutableHashSet<string> ReadEffects(string value) {
    if (value is "none") { return []; }

    ImmutableHashSet<string> chosen = [.. value.Split(',')];
    return chosen.Except(_everyEffect).FirstOrDefault() is { } unknown
      ? throw new FormatException($"--effects: there is no '{unknown}'.")
      : chosen;
  }

  /// <summary>Returns the camera that sees the shot. Both of them see the same meters at the target.</summary>
  public ICamera CreateCamera() {
    // The ends of the limits, in degrees, can be a little out of them in radians.
    var yaw = Math.Clamp(float.DegreesToRadians(Yaw), -MathF.Tau, MathF.Tau);
    var elevation = Math.Clamp(float.DegreesToRadians(Elevation), PerspectiveCamera.MINIMUM_ELEVATION,
      PerspectiveCamera.MAXIMUM_ELEVATION);
    if (!HasPerspective) {
      return new OrbitCamera {
        Target = Target, StartingYaw = yaw, StartingHeight = ViewHeight, Elevation = elevation
      };
    }

    var camera = new PerspectiveCamera {
      Target = Target, StartingYaw = yaw, StartingHeight = ViewHeight, Elevation = elevation,
      FieldOfView = Math.Clamp(float.DegreesToRadians(FieldOfView), PerspectiveCamera.MINIMUM_FIELD_OF_VIEW,
        PerspectiveCamera.MAXIMUM_FIELD_OF_VIEW)
    };
    SetPlanes(camera);
    return camera;
  }

  /// <summary>Puts the planes of a perspective around the place, which a zoom makes closer or farther.</summary>
  public static void SetPlanes(ICamera camera) {
    if (camera is PerspectiveCamera perspective) {
      perspective.CustomPlanes = new ClipPlanes(camera.Distance * 0.2f, camera.Distance + DEPTH);
    }
  }

  /// <summary>Gives a frame the camera, the light, and the effects.</summary>
  public void Apply(RenderFrame frame, ICamera camera, float aspect) {
    frame.View = camera.View;
    frame.Projection = camera.GetProjection(aspect);
    frame.SunDirection = SunDirection;
    frame.SunColor = new Vector3(1, 0.8f, 0.5f) * SunStrength;
    frame.AmbientSky = new Vector3(0.95f, 1, 1.15f) * Ambient;
    frame.AmbientGround = new Vector3(0.75f, 0.6f, 0.42f) * Ambient;
    var distance = camera.Distance;
    frame.AmbientOcclusion = Has("occlusion") ? new AmbientOcclusion(0.7f, 1.4f) : AmbientOcclusion.Disabled;
    frame.Bloom = Has("bloom") ? new Bloom(Bloom.X, Bloom.Y) : Sylphie.Graphics.Bloom.Disabled;
    var dust = new Vector3(1, 0.93f, 0.75f);
    frame.Air = Has("air") ? new Air(dust, Air, -1, 11) : Sylphie.Graphics.Air.Disabled;
    if (Has("air")) {
      // From the steps of the door to who is on the path, and inside of the heights of the other air.
      frame.AddAirPatch(new AirPatch(new Vector3(-3.5f, 3.5f, -0.5f), new Vector3(7, 4.5f, 4.5f), dust, Beam));
    }

    frame.Fog = Has("fog") ? new Fog(new Vector3(0.012f, 0.016f, 0.014f), 0.03f, distance + 8) : Fog.Disabled;
    frame.DepthOfField =
      Has("focus") ? new DepthOfField(distance + FocusOffset, Focus.X, Focus.Y) : DepthOfField.Disabled;
    frame.ColorGrading = Has("colors")
      ? new ColorGrading(Exposure, 0.14f, -0.08f, new Vector4(1, 0.93f, 0.78f, 0.5f))
      : ColorGrading.Disabled;
  }

  private bool Has(string effect)
    => Effects.Contains(effect);
}
