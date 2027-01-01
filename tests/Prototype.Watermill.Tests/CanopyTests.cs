// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Prototype.Watermill.Tests;

public sealed class CanopyTests {
  private const float ASPECT = 16 / 9f;

  /// <summary>These trees only exist for their shadows, so no shot may show a part of them.</summary>
  [Theory]
  [InlineData("--fov", "22")]
  [InlineData("--fov", "12")]
  [InlineData("--fov", "35")]
  [InlineData("--elevation", "30")]
  [InlineData("--camera", "orthographic")]
  public void NoShotSeesIt(string name, string value) {
    var options = Options.Parse([name, value]);
    var camera = options.CreateCamera();
    var view = camera.View * camera.GetProjection(ASPECT);
    var canopy = Canopy.Build(options.SunDirection, view);
    Assert.NotEmpty(canopy.Indices);
    Assert.DoesNotContain(canopy.Vertices, vertex =>
    {
      var clip = Vector4.Transform(new Vector4(vertex.Position, 1), view);
      return clip.W > 0 && MathF.Abs(clip.X) < clip.W && MathF.Abs(clip.Y) < clip.W && clip.Z > 0 && clip.Z < clip.W;
    });
  }

  /// <summary>The sun reaches the characters, and most of the rest is in the shade.</summary>
  [Fact]
  public void LeavesTheCharactersInTheSun() {
    var sun = new Options().SunDirection;
    Assert.All(MillFile.People, name => Assert.True(Canopy.IsLit(MillFile.GetNode(name).World.Translation, sun), name));

    var lit = 0;
    for (var x = -20; x < 20; x++)
      for (var z = -20; z < 14; z++)
        if (Canopy.IsLit(new Vector3(x, 0, z), sun)) { lit++; }

    Assert.InRange(lit / (40 * 34f), 0.1f, 0.5f);
  }
}
