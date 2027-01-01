// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Prototype.Watermill.Tests;

public sealed class OptionsTests {
  /// <summary>Without options, the program shows the shot and the light that were approved.</summary>
  [Fact]
  public void StartsWithTheChosenShot() {
    var options = Options.Parse([]);
    var camera = Assert.IsType<PerspectiveCamera>(options.CreateCamera());
    Assert.Equal((new Vector3(0.6f, 1.9f, 0), 0, 19, 14), GetShot(camera));
    Assert.Equal(float.DegreesToRadians(22), camera.FieldOfView);
    // A closer farthest plane than the one of the camera gives the shadows more detail.
    Assert.Equal(new ClipPlanes(camera.Distance * 0.2f, camera.Distance + 48), camera.Planes);
    Assert.Equal((0.065f, 0.002f, 0.01f, 4.6f), (options.Ambient, options.Air, options.Beam, options.SunStrength));
    Assert.Equal(6, options.Effects.Count);
  }

  [Fact]
  public void ReadsEveryPartOfAShot() {
    var options = Options.Parse([
      "--size", "3840x2160", "--camera", "orthographic", "--target", "1,-2.5,3", "--yaw", "10", "--elevation", "30",
      "--fov", "12", "--height", "9", "--sun", "-40,35", "--focus", "4,0.5", "--water", "off", "--time", "7.5"
    ]);
    Assert.Equal((3840, 2160, 7.5f, false), (options.Width, options.Height, options.Time, options.HasWater));
    Assert.Equal((new Vector3(1, -2.5f, 3), 10, 30, 9), GetShot(Assert.IsType<OrbitCamera>(options.CreateCamera())));
    var other = Assert.IsType<PerspectiveCamera>((options with { HasPerspective = true }).CreateCamera());
    Assert.Equal((new Vector3(1, -2.5f, 3), 10, 30, 9), GetShot(other));
    Assert.Equal(float.DegreesToRadians(12), other.FieldOfView);
    Assert.Equal((new Vector2(-40, 35), new Vector2(4, 0.5f)), (options.Sun, options.Focus));
  }

  /// <summary>An effect that is off takes no time, and the others keep their values.</summary>
  [Fact]
  public void TurnsOnOnlyTheChosenEffects() {
    var frame = new RenderFrame();
    Options.Parse(["--effects", "air,focus"]).Apply(frame, new PerspectiveCamera(), 16 / 9f);
    Assert.NotEqual(Air.Disabled, frame.Air);
    Assert.NotEqual(DepthOfField.Disabled, frame.DepthOfField);
    Assert.Equal(Bloom.Disabled, frame.Bloom);
    Assert.Equal(AmbientOcclusion.Disabled, frame.AmbientOcclusion);
    Assert.Empty(Options.Parse(["--effects", "none"]).Effects);
  }

  /// <summary>The air is in front of the door, and the bridge keeps its dark side.</summary>
  [Fact]
  public void TheBeamIsInFrontOfTheDoorAndNotOverTheBridge() {
    var frame = new RenderFrame();
    Options.Parse([]).Apply(frame, new PerspectiveCamera(), 16 / 9f);
    var beam = Assert.Single(frame.AirPatches.ToArray());
    // There, the density is at least a quarter of the one of the center.
    Assert.True(GetDistance(new Vector3(-3.9f, 1.4f, -2)) < 0.7f);
    Assert.True(GetDistance(new Vector3(7.5f, 1, 2)) > 1);
    // Beyond the heights of the other air, it would change the light of the whole scene.
    Assert.InRange(beam.Position.Y - beam.Radius.Y, frame.Air.Bottom, frame.Air.Top);
    Assert.InRange(beam.Position.Y + beam.Radius.Y, frame.Air.Bottom, frame.Air.Top);

    frame.Clear();
    Options.Parse(["--effects", "bloom"]).Apply(frame, new PerspectiveCamera(), 16 / 9f);
    Assert.Empty(frame.AirPatches.ToArray());

    // The edge is at 1.
    float GetDistance(Vector3 place) {
      return ((place - beam.Position) / beam.Radius).Length();
    }
  }

  /// <summary>The ends of the limits are the ones of the cameras, in degrees.</summary>
  [Theory]
  [InlineData("-360", "10", "10", "7")]
  [InlineData("360", "80", "60", "16")]
  public void AcceptsTheLimitsOfTheCameras(string yaw, string elevation, string fieldOfView, string height) {
    var options = Options.Parse(["--yaw", yaw, "--elevation", elevation, "--fov", fieldOfView, "--height", height]);
    Assert.NotNull(options.CreateCamera());
    Assert.NotNull((options with { HasPerspective = false }).CreateCamera());
  }

  [Theory]
  [InlineData("--yaw", "361")]
  [InlineData("--elevation", "9")]
  [InlineData("--fov", "61")]
  [InlineData("--height", "4")]
  [InlineData("--size", "1920")]
  [InlineData("--size", "0x1080")]
  [InlineData("--camera", "wide")]
  [InlineData("--target", "1,2")]
  [InlineData("--fov", "wide")]
  [InlineData("--effects", "bloom,glow")]
  [InlineData("--water", "yes")]
  [InlineData("--density", "32")]
  public void RefusesWhatIsNotValid(string name, string value)
    => Assert.StartsWith(name, Assert.Throws<FormatException>(() => Options.Parse([name, value])).Message,
      StringComparison.Ordinal);

  [Fact]
  public void RefusesAnOptionWithoutAValue()
    => Assert.Throws<FormatException>(() => Options.Parse(["--air"]));

  /// <summary>Returns the target, the degrees around it and above the ground, and the meters on the screen.</summary>
  private static (Vector3 Target, float Yaw, float Elevation, float Height) GetShot(ICamera camera)
    => (camera.Target, MathF.Round(float.RadiansToDegrees(camera.Yaw), 2),
      MathF.Round(float.RadiansToDegrees(MathF.Asin(camera.Direction.Y)), 2), camera.Height);
}
