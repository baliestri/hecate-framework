// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class LiquidUniformsTests {
  private readonly static Vector3[] _points = [new(0, 0, 0), new(1.5f, 2, -3), new(-4, -1.25f, 2), new(3, 0.01f, 5)];

  /// <summary>The shader finds how deep a point is only from where the screen shows it and from its depth.</summary>
  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void FindTheHeightOfWhatTheScreenShows(bool hasPerspective) {
    var target = new Vector3(0.5f, 0, -1);
    var orbit = new OrbitCamera { Target = target };
    var perspective = new PerspectiveCamera { Target = target };
    var matrix = hasPerspective
      ? perspective.View * perspective.GetProjection(16 / 9f)
      : orbit.View * orbit.GetProjection(16 / 9f);
    var uniforms = LiquidUniforms.Create(matrix, new Liquid(Vector4.One));
    foreach (var point in _points) {
      var clip = Vector4.Transform(new Vector4(point, 1), matrix);
      var place = clip / clip.W;
      Assert.Equal(point.Y, Vector4.Dot(place, uniforms.Height) / Vector4.Dot(place, uniforms.Weight), 0.003f);
    }
  }

  [Fact]
  public void HaveTheClarity()
    => Assert.Equal(0.7f, LiquidUniforms.Create(Matrix4x4.Identity, new Liquid(Vector4.One) { Clarity = 0.7f }).Look.X);
}
