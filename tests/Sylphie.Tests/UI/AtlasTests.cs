// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Assets;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class AtlasTests : IDisposable {
  private readonly static FontFace _face = new("VarelaRound-Regular.ttf", 20);
  private readonly ImageFile _file = TestImage.Create();

  public void Dispose()
    => File.Delete(_file.Path);

  [Fact]
  public void DrawsTheFontsForTheHeightOfTheWindow() {
    var atlas = new Atlas([_face], [_file]);
    Assert.True(atlas.Update(1080, 0));
    var line = atlas.GetFont(_face).LineHeight;
    Assert.False(atlas.Update(1080, 1));
    // The previous fonts stay while the height changes.
    Assert.False(atlas.Update(1500, 1));
    Assert.False(atlas.Update(2160, 1));
    Assert.False(atlas.Update(2160, 0.2f));
    Assert.Equal((2, 1), (atlas.Scale, atlas.DrawnScale));
    Assert.True(atlas.Update(2160, 0.1f));
    Assert.Equal(line * 2, atlas.GetFont(_face).LineHeight, 0.01f);
  }

  [Fact]
  public void SmallWindowsKeepTextReadable() {
    var atlas = new Atlas([_face], []);
    atlas.Update(100, 0);
    Assert.Equal(0.5f, atlas.Scale);
  }

  [Fact]
  public void HasTheSolidPixelsAndTheImagesWhereItSays() {
    var atlas = new Atlas([_face], [_file]);
    atlas.Update(1080, 0);
    var canvas = new Canvas(atlas);
    canvas.Begin(new Vector2(100, 100));
    canvas.Fill(new RectangleF(0, 0, 9, 9), Vector4.One);
    Assert.Equal<byte>([255, 255, 255, 255], GetPixel(atlas.Image, canvas.Quads[0].Source.X, canvas.Quads[0].Source.Y));
    var image = atlas.GetImage(_file);
    Assert.Equal(new Vector2(2, 1), image.Size);
    Assert.Equal<byte>([255, 0, 0, 255], GetPixel(atlas.Image, image.Source.X, image.Source.Y));
  }

  [Fact]
  public void WhatWasNotGivenIsAnError() {
    var atlas = new Atlas([_face], []);
    Assert.Throws<InvalidOperationException>(() => atlas.Image);
    atlas.Update(1080, 0);
    Assert.Contains("21",
      Assert.Throws<InvalidOperationException>(() => atlas.GetFont(_face with { Size = 21 })).Message,
      StringComparison.Ordinal);
    Assert.Throws<InvalidOperationException>(() => atlas.GetImage(_file));
    Assert.Throws<ArgumentException>(() => new Atlas([], []));
    Assert.Throws<AssetException>(() => new Atlas([_face], [new ImageFile("missing.png")]));
    Assert.Throws<AssetException>(() => new Atlas([new FontFace("missing.ttf", 20)], []).Update(1080, 0));
  }

  [Fact]
  public void TooMuchToFitIsAnError() {
    var atlas = new Atlas(Enumerable.Range(0, 40).Select(index => _face with { Size = 200 + index }), []);
    Assert.Contains("4096", Assert.Throws<AssetException>(() => atlas.Update(1080, 0)).Message,
      StringComparison.Ordinal);
  }

  private static byte[] GetPixel(ImageData image, float x, float y)
    => image.Pixels[(((int)(y * image.Height) * image.Width + (int)(x * image.Width)) * 4)..][..4];
}
