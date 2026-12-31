// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Sylphie.Assets;

namespace Prototype.Watermill.Tests;

public sealed partial class WaterTests {
  private readonly static MeshData _reflection =
    Water.Reflect([(MillFile.GetMesh("Wood"), Matrix4x4.Identity)], new Options().SunDirection);

  /// <summary>The script that makes the ground and the program must agree.</summary>
  [Fact]
  public void HasTheHeightOfTheGround() {
    var land = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Assets", "land.py"));
    Assert.Equal(Water.HEIGHT, float.Parse(Height().Match(land).Groups["height"].Value, CultureInfo.InvariantCulture));
  }

  [Fact]
  public void TheReflectionIsUnderTheWater() {
    Assert.NotEmpty(_reflection.Vertices);
    Assert.All(_reflection.Vertices, vertex => Assert.True(vertex.Position.Y <= Water.HEIGHT));
  }

  /// <summary>A mirror changes the order of the corners. Without that, the renderer would show only what is behind.</summary>
  [Fact]
  public void TheReflectionKeepsItsFronts() {
    for (var index = 0; index < _reflection.Indices.Length; index += 3) {
      var (a, b, c) = (Get(index), Get(index + 1), Get(index + 2));
      var front = Vector3.Cross(b.Position - a.Position, c.Position - a.Position);
      if (front.Length() > 0.0001f) { Assert.True(Vector3.Dot(front, a.Normal) > 0); }
    }

    static MeshVertex Get(int index) {
      return _reflection.Vertices[_reflection.Indices[index]];
    }
  }

  [GeneratedRegex(@"^WATER = (?<height>-?[\d.]+)$", RegexOptions.Multiline | RegexOptions.ExplicitCapture, 1000)]
  private static partial Regex Height();
}
