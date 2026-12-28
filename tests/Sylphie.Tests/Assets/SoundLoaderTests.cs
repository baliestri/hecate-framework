// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;

namespace Sylphie.Tests.Assets;

public sealed class SoundLoaderTests : IDisposable {
  private const int RATE = SoundData.SAMPLE_RATE;
  private readonly string _path = Path.GetTempFileName();

  public void Dispose()
    => File.Delete(_path);

  [Fact]
  public void ReadsSixteenBits() {
    var sound = Load(TestWave.Create(TestWave.PCM, 1, RATE, 16, 0x00, 0x40, 0x00, 0x80, 0xFF, 0x7F));
    Assert.Equal(1, sound.Channels);
    Assert.Equal([0.5f, -1, 32767f / 32768], sound.Samples);
  }

  [Theory]
  [InlineData(TestWave.PCM)]
  [InlineData(TestWave.EXTENSIBLE)]
  public void ReadsTwentyFourBits(short encoding) {
    var sound = Load(TestWave.Create(encoding, 1, RATE, 24, 0x00, 0x00, 0x40, 0x00, 0x00, 0x80, 0x01, 0x00, 0x00));
    Assert.Equal([0.5f, -1, 1f / 8388608], sound.Samples);
  }

  [Fact]
  public void ReadsFloatsInStereo() {
    var sound = Load(TestWave.Create(TestWave.FLOAT, 2, RATE, 32,
      [.. TestWave.Number(0.25f), .. TestWave.Number(-0.75f)]));
    Assert.Equal(2, sound.Channels);
    Assert.Equal([0.25f, -0.75f], sound.Samples);
  }

  [Fact]
  public void AnotherRateSaysWhichOneItFound() {
    var message = Refuse(TestWave.Create(TestWave.PCM, 1, 44100, 16, new byte[2]));
    Assert.Contains("44100", message, StringComparison.Ordinal);
    Assert.Contains("48000", message, StringComparison.Ordinal);
  }

  [Theory]
  [InlineData(TestWave.PCM, 3, 16, 6)]
  [InlineData(TestWave.PCM, 0, 16, 2)]
  [InlineData(TestWave.PCM, 1, 0, 2)]
  [InlineData(TestWave.PCM, 1, 8, 1)]
  [InlineData(TestWave.PCM, 1, 32, 4)]
  [InlineData(TestWave.FLOAT, 1, 64, 8)]
  [InlineData(2, 1, 16, 2)]
  public void RefusesOtherFormats(short encoding, short channels, short bits, int length)
    => Refuse(TestWave.Create(encoding, channels, RATE, bits, new byte[length]));

  [Fact]
  public void RefusesASoundWithoutSamples()
    => Refuse(TestWave.Create(TestWave.PCM, 1, RATE, 16));

  [Fact]
  public void RefusesHalfAFrame()
    => Refuse(TestWave.Create(TestWave.PCM, 2, RATE, 16, new byte[2]));

  [Theory]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  public void RefusesWhatIsNotANumber(float sample)
    => Refuse(TestWave.Create(TestWave.FLOAT, 1, RATE, 32, TestWave.Number(sample)));

  [Fact]
  public void RefusesFilesWithoutTheirParts() {
    var format = TestWave.Format(TestWave.PCM, 1, RATE, 16);
    var data = TestWave.Chunk("data", new byte[2]);
    Refuse(TestWave.Join(format));
    Refuse(TestWave.Join(data));
    Refuse(TestWave.Join(TestWave.Chunk("fmt ", 1, 0), data));
    Refuse([.. "RIFX"u8, .. TestWave.Join(format, data)[4..]]);
  }

  [Theory]
  [InlineData(0)]
  [InlineData(11)]
  [InlineData(30)]
  [InlineData(-1)]
  [InlineData(-5)]
  public void RefusesFilesThatWereCut(int length) {
    var file = TestWave.Create(TestWave.PCM, 1, RATE, 16, new byte[4]);
    Refuse(length < 0 ? file[..^-length] : file[..length]);
  }

  [Fact]
  public void RefusesASizeBeyondTheFile()
    => Refuse(TestWave.Join(TestWave.Format(TestWave.PCM, 1, RATE, 16),
      [.. "data"u8, .. TestWave.Number(-1), 0, 0]));

  [Fact]
  public void MissingFilesNameThePath()
    => Assert.Contains("missing.wav", Assert.Throws<AssetException>(() => SoundLoader.Load("missing.wav")).Message,
      StringComparison.Ordinal);

  private SoundData Load(byte[] file) {
    File.WriteAllBytes(_path, file);
    return SoundLoader.Load(_path);
  }

  private string Refuse(byte[] file) {
    var message = Assert.Throws<AssetException>(() => Load(file)).Message;
    Assert.Contains(_path, message, StringComparison.Ordinal);
    return message;
  }
}
