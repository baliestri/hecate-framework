// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Buffers.Binary;
using Sylphie.Assets;

namespace Sylphie.Tests.Assets;

public sealed class MusicLoaderTests : IDisposable {
  private readonly string _path = Path.GetTempFileName();

  public void Dispose()
    => File.Delete(_path);

  [Fact]
  public void ReadsBothSides() {
    using var reader = TestMusic.Low.Open();
    var samples = Read(reader, 4800);
    Assert.Equal(0.5f, TestMusic.Measure(samples, 400), 0.01f);
    Assert.Equal(0.25f, TestMusic.Measure(samples, 400, 1), 0.01f);
  }

  [Fact]
  public void PutsMonoOnBothSides() {
    using var reader = MusicLoader.Load(TestMusic.GetPath("mono")).Open();
    var samples = Read(reader, 4800);
    Assert.Equal(0.5f, TestMusic.Measure(samples, 400), 0.01f);
    Assert.All(samples.Chunk(2), frame => Assert.Equal(frame[0], frame[1]));
  }

  [Fact]
  public void TheBlocksDoNotChangeTheSamples() {
    using var whole = TestMusic.Low.Open();
    using var parts = TestMusic.Low.Open();
    float[] joined = [.. Read(parts, 1), .. Read(parts, 1999), .. Read(parts, 1000)];
    Assert.Equal(Read(whole, 3000), joined);
  }

  [Fact]
  public void EndsWithItsLastFrame() {
    using var reader = TestMusic.High.Open();
    Read(reader, SoundData.SAMPLE_RATE - 100);
    float[] end = [.. Enumerable.Repeat(9f, 400)];
    Assert.Equal(100, reader.Read(end));
    Assert.All(end[200..], sample => Assert.Equal(0, sample));
    Assert.Equal(0, reader.Read(end));
  }

  [Fact]
  public void RestartsFromTheFirstFrame() {
    using var reader = TestMusic.Low.Open();
    var before = Read(reader, 1000);
    Read(reader, 5000);
    reader.Restart();
    Assert.Equal(before, Read(reader, 1000));
  }

  [Fact]
  public void TheSameMusicOpensTwice() {
    using var first = TestMusic.Low.Open();
    Read(first, 5000);
    using var second = TestMusic.Low.Open();
    first.Restart();
    Assert.Equal(Read(first, 1000), Read(second, 1000));
  }

  [Fact]
  public void AClosedReaderRefusesToRead() {
    var reader = TestMusic.Low.Open();
    reader.Dispose();
    reader.Dispose();
    Assert.Throws<ObjectDisposedException>(() => reader.Read(new float[2]));
    Assert.Throws<ObjectDisposedException>(reader.Restart);
  }

  [Fact]
  public void ABlockNeedsBothSides() {
    using var reader = TestMusic.Low.Open();
    Assert.Throws<ArgumentException>(() => reader.Read(new float[3]));
  }

  [Theory]
  [InlineData("slow", "44100")]
  [InlineData("three", "3 channels")]
  [InlineData("flac", "Vorbis")]
  public void RefusesOtherFormats(string name, string reason) {
    var error = Assert.Throws<AssetException>(() => MusicLoader.Load(TestMusic.GetPath(name)));
    Assert.Contains(reason, error.Message, StringComparison.Ordinal);
    Assert.Contains(name, error.Message, StringComparison.Ordinal);
  }

  [Theory]
  [InlineData(0)]
  [InlineData(40)]
  [InlineData(1000)]
  [InlineData(4000)]
  [InlineData(-1)]
  public void RefusesFilesThatEndTooEarly(int length) {
    var file = File.ReadAllBytes(TestMusic.GetPath("low"));
    Refuse(length < 0 ? file[..^1] : file[..length]);
  }

  [Fact]
  public void RefusesFilesWithoutTheirLastPage() {
    var file = File.ReadAllBytes(TestMusic.GetPath("low"));
    Assert.Contains("ends before", Refuse(file[..file.AsSpan().LastIndexOf("OggS"u8)]), StringComparison.Ordinal);
  }

  [Fact]
  public void RefusesFilesWithoutSamples() {
    // The first two pages only describe the music, and here the second one says that it is the last.
    var file = File.ReadAllBytes(TestMusic.GetPath("low"));
    var second = file.AsSpan(1).IndexOf("OggS"u8) + 1;
    var third = file.AsSpan(second + 1).IndexOf("OggS"u8) + second + 1;
    var page = file.AsSpan(second, third - second);
    page[5] |= 4;
    page.Slice(22, 4).Clear();
    var checksum = 0u;
    foreach (var value in page) {
      checksum ^= (uint)value << 24;
      for (var bit = 0; bit < 8; bit++) checksum = checksum << 1 ^ (checksum >> 31 == 1 ? 0x04C11DB7u : 0);
    }

    BinaryPrimitives.WriteUInt32LittleEndian(page[22..], checksum);
    Assert.Contains("no samples", Refuse(file[..third]), StringComparison.Ordinal);
  }

  /// <summary>A wrong byte can make the decoder ask for a lot of memory, or return samples that are not numbers.</summary>
  [Fact]
  public void RefusesFilesWithAWrongByte() {
    var file = File.ReadAllBytes(TestMusic.GetPath("low"));
    for (var index = 0; index < file.Length; index += 97) {
      file[index] ^= 0x10;
      Refuse(file);
      file[index] ^= 0x10;
    }
  }

  [Fact]
  public void RefusesWhatIsNotMusic() {
    File.WriteAllText(_path, "This is only a text, which is longer than the beginning of a file.");
    Assert.Throws<AssetException>(() => MusicLoader.Load(_path));
  }

  [Fact]
  public void RefusesAMissingFile()
    => Assert.Throws<AssetException>(() => MusicLoader.Load("missing.ogg"));

  /// <summary>Returns the reason for refusing a file.</summary>
  private string Refuse(byte[] file) {
    File.WriteAllBytes(_path, file);
    var reason = Assert.Throws<AssetException>(() => MusicLoader.Load(_path)).Message;
    Assert.Contains(_path, reason, StringComparison.Ordinal);
    return reason;
  }

  private static float[] Read(MusicReader reader, int frames) {
    var samples = new float[frames * 2];
    Assert.Equal(frames, reader.Read(samples));
    return samples;
  }
}
