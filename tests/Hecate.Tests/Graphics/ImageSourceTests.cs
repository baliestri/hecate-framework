// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Graphics;

namespace Hecate.Tests.Graphics;

public sealed class ImageSourceTests {
  private const int PITCH = ImageUploadPlan.ROW_ALIGNMENT;

  [Theory]
  [InlineData(0, 1, 0)]
  [InlineData(1, 0, 0)]
  [InlineData(-1, -1, 4)]
  [InlineData(ImageSource.GREATEST_SIDE + 1, 1, (ImageSource.GREATEST_SIDE + 1) * 4)]
  [InlineData(1, ImageSource.GREATEST_SIDE + 1, (ImageSource.GREATEST_SIDE + 1) * 4)]
  [InlineData(2, 2, 15)]
  [InlineData(2, 2, 17)]
  [InlineData(65536, 65536, 0)] // The bytes would be 0 in 32 bits.
  public void RefusesASizeThatIsNotValid(int width, int height, int bytes) {
    var pixels = new byte[bytes];
    Assert.Throws<ArgumentOutOfRangeException>("image",
      () => ImageSource.Create(new ImageData(width, height, pixels), ImageFilter.Linear, "image"));
    Assert.Throws<ArgumentOutOfRangeException>("images",
      () => ImageSource.Create(new ModelImage(width, height, pixels, ImageFilter.Linear), "images"));
  }

  [Fact]
  public void RefusesAFilterThatDoesNotExist() {
    const ImageFilter UNKNOWN = (ImageFilter)7;
    Assert.Throws<ArgumentOutOfRangeException>("image",
      () => ImageSource.Create(new ImageData(1, 1, new byte[4]), UNKNOWN, "image"));
    Assert.Throws<ArgumentOutOfRangeException>("image",
      () => ImageSource.Create(new ModelImage(1, 1, new byte[4], UNKNOWN), "image"));
  }

  [Fact]
  public void RefusesWhatIsNull() {
    Assert.Throws<ArgumentNullException>("image",
      () => ImageSource.Create(null!, ImageFilter.Linear, "image"));
    Assert.Throws<ArgumentNullException>("image", () => ImageSource.Create(null!, "image"));
    Assert.Throws<ArgumentNullException>("image",
      () => ImageSource.Create(new ImageData(1, 1, null!), ImageFilter.Linear, "image"));
    Assert.Throws<ArgumentNullException>("image",
      () => ImageSource.Create(new ModelImage(1, 1, null!, ImageFilter.Linear), "image"));
  }

  [Fact]
  public void TheWidestImageHasARowInTheLeastStep() {
    var image = ImageSource.Create(
      new ImageData(ImageSource.GREATEST_SIDE, 1, new byte[ImageSource.GREATEST_SIDE * 4]), ImageFilter.Linear,
      "image");
    Assert.Equal(ImageUpload.LEAST_BYTES_PER_FRAME, image.Rows.RowSize);
  }

  /// <summary>What a plan divides, put together again, is the whole image, and nothing else changes.</summary>
  /// <param name="width">Width of the image, which does not complete a row.</param>
  /// <param name="isMultiplied">Whether the colors are multiplied by the alpha.</param>
  [Theory]
  [InlineData(1, true)]
  [InlineData(61, true)]
  [InlineData(61, false)]
  public void WritesEachRowInItsPlace(int width, bool isMultiplied) {
    const int HEIGHT = 7;
    const byte UNTOUCHED = 171;
    var pixels = new byte[width * HEIGHT * 4];
    for (var index = 0; index < pixels.Length; index++) pixels[index] = (byte)(index * 31);

    var image = isMultiplied
      ? ImageSource.Create(new ImageData(width, HEIGHT, pixels), ImageFilter.Linear, "image")
      : ImageSource.Create(new ModelImage(width, HEIGHT, pixels, ImageFilter.Linear), "image");
    var target = new byte[PITCH * HEIGHT];
    Array.Fill(target, UNTOUCHED);
    image.Write(0, 2, target, PITCH);
    image.Write(2, 4, target.AsSpan(2 * PITCH), PITCH);
    image.Write(6, 1, target.AsSpan(6 * PITCH), PITCH);
    var expected = new byte[pixels.Length];
    SceneImage.Encode(pixels, expected, isMultiplied);
    for (var row = 0; row < HEIGHT; row++) {
      var written = target.AsSpan(row * PITCH, PITCH);
      Assert.Equal(expected.AsSpan(row * width * 4, width * 4), written[..(width * 4)]);
      Assert.Equal(-1, written[(width * 4)..].IndexOfAnyExcept(UNTOUCHED));
    }
  }

  [Fact]
  public void WritingAllocatesNothing() {
    var image = ImageSource.Create(new ImageData(256, 64, new byte[256 * 64 * 4]), ImageFilter.Linear, "image");
    var target = new byte[1024 * 64];
    Assert.Equal(0, Garbage.Measure(() => image.Write(0, 64, target, 1024)));
  }
}
