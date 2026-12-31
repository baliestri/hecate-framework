// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class MeshSurfaceTests {
  private readonly static ImageId _image = new(7);
  private readonly static ImageId[] _images = [new(3), new(5)];

  [Fact]
  public void AMeshWithoutAnImageHasNone() {
    var mesh = Create();
    Assert.Equal(default, MeshSurface.Create(mesh));
    Assert.Equal(default, MeshSurface.Create(mesh, _images));
    Assert.Null(default(MeshSurface).Image);
    Assert.False(default(MeshSurface).HasMask);
  }

  /// <summary>Without this, a wall with an image would silently appear without it.</summary>
  [Fact]
  public void AMeshThatAsksForAnImageNeedsIt() {
    var error = Assert.Throws<ArgumentException>(() => MeshSurface.Create(Create(1)));
    Assert.Contains("Mesh 'Wall'", error.Message, StringComparison.Ordinal);
  }

  [Fact]
  public void TakesTheImageOfItsPlace()
    => Assert.Equal(new MeshSurface(_images[1], 0), MeshSurface.Create(Create(1), _images));

  [Theory]
  [InlineData(2)]
  [InlineData(-1)]
  public void RefusesAPlaceThatIsNotInTheList(int place) {
    var error = Assert.Throws<ArgumentException>(() => MeshSurface.Create(Create(place), _images));
    Assert.Contains("Mesh 'Wall'", error.Message, StringComparison.Ordinal);
  }

  /// <summary>What is made in code has no list of images, so the one that it is given counts.</summary>
  [Theory]
  [InlineData(null)]
  [InlineData(1)]
  public void AnImageThatIsGivenAlwaysCounts(int? place)
    => Assert.Equal(new MeshSurface(_image, 0), MeshSurface.Create(Create(place), _image));

  [Theory]
  [InlineData(null, 0f, false)]
  [InlineData(0f, 0f, false)]
  [InlineData(0.5f, 0.5f, true)]
  [InlineData(1f, 1f, true)]
  [InlineData(1.5f, 1.5f, true)]
  [InlineData(float.PositiveInfinity, float.PositiveInfinity, true)]
  public void OnlyALimitAboveZeroLeavesHoles(float? cutoff, float expected, bool hasMask) {
    foreach (var surface in new[] {
               MeshSurface.Create(Create(0, cutoff), _image), MeshSurface.Create(Create(0, cutoff), _images)
             })
      Assert.Equal((expected, hasMask), (surface.Cutoff, surface.HasMask));
  }

  [Theory]
  [InlineData(-0.1f)]
  [InlineData(float.NaN)]
  [InlineData(float.NegativeInfinity)]
  public void RefusesALimitThatIsNotOne(float cutoff) {
    Assert.Throws<ArgumentException>(() => MeshSurface.Create(Create(0, cutoff), _image));
    Assert.Throws<ArgumentException>(() => MeshSurface.Create(Create(0, cutoff), _images));
  }

  [Fact]
  public void AMaskNeedsAnImage() {
    Assert.Throws<ArgumentException>(() => MeshSurface.Create(Create(null, 0.5f)));
    Assert.Throws<ArgumentException>(() => MeshSurface.Create(Create(null, 0.5f), _images));
  }

  private static MeshData Create(int? image = null, float? cutoff = null)
    => new("Wall", [], []) { Image = image, AlphaCutoff = cutoff };
}
