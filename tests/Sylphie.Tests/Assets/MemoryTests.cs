// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Text;
using Sylphie.Assets;

namespace Sylphie.Tests.Assets;

/// <summary>What is read from memory, without a file.</summary>
public sealed class MemoryTests {
  public static TheoryData<string> Kinds => ["model", "image", "font", "sound", "music", "color table"];

  [Fact]
  public void ReadsAModel() {
    var model = ModelLoader.Read(TestModel.Create(), "triangle");
    var mesh = Assert.Single(model.Meshes);
    Assert.Equal([Vector3.Zero, Vector3.UnitX, Vector3.UnitY], mesh.Vertices.Select(vertex => vertex.Position));
    Assert.Equal([0u, 1u, 2u], mesh.Indices);
    Assert.Equal("Shape", Assert.Single(model.Nodes).Name);
  }

  [Fact]
  public void ReadsASound()
    => Assert.Equal([-0.5f],
      SoundLoader.Read(TestWave.Create(TestWave.PCM, 1, SoundData.SAMPLE_RATE, 16, 0x00, 0xC0), "half").Samples);

  [Fact]
  public void ReadsAnImage()
    => Assert.Equal<byte>([255, 0, 0, 255, 100, 50, 0, 128], ImageLoader.Read(GetContent("image"), "pixels").Pixels);

  [Fact]
  public void ReadsAFont() {
    var path = Path.Combine(AppContext.BaseDirectory, "VarelaRound-Regular.ttf");
    var (loaded, read) = (FontLoader.Load(path, 22), FontLoader.Read(File.ReadAllBytes(path), "font", 22));
    Assert.Equal(loaded.Image.Pixels, read.Image.Pixels);
    Assert.Equal(loaded.Glyphs, read.Glyphs);
  }

  [Fact]
  public void ReadsMusicAndKeepsItsOwnCopy() {
    var content = GetContent("music");
    var music = MusicLoader.Read(content, "low");
    Array.Clear(content);
    using var reader = music.Open();
    var samples = new float[9600];
    Assert.Equal(4800, reader.Read(samples));
    Assert.Equal(0.5f, TestMusic.Measure(samples, 400), 0.01f);
  }

  [Theory]
  [MemberData(nameof(Kinds))]
  public void DoesNotChangeTheContent(string kind) {
    var content = GetContent(kind);
    byte[] before = [.. content];
    Read(kind, content, "name");
    Assert.Equal(before, content);
  }

  [Theory]
  [MemberData(nameof(Kinds))]
  public void ADamagedContentSaysItsName(string kind) {
    foreach (var content in new[] { [], "not an asset"u8.ToArray(), GetContent(kind)[..40] }) {
      var error = Assert.Throws<AssetException>(() => Read(kind, content, "some/name"));
      Assert.StartsWith($"Cannot load {kind} 'some/name': ", error.Message, StringComparison.Ordinal);
    }
  }

  [Theory]
  [MemberData(nameof(Kinds))]
  public void NeedsAContentAndAName(string kind) {
    Assert.Throws<ArgumentNullException>(() => Read(kind, null!, "name"));
    Assert.Throws<ArgumentException>(() => Read(kind, [1], " "));
  }

  private static byte[] GetContent(string kind)
    => kind switch {
      "model" => TestModel.Create(),
      "image" => Convert.FromBase64String(ImageLoaderTests.PNG),
      "font" => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "VarelaRound-Regular.ttf")),
      "sound" => TestWave.Create(TestWave.PCM, 1, SoundData.SAMPLE_RATE, 16, 0x00, 0xC0),
      "color table" => Encoding.UTF8.GetBytes("LUT_3D_SIZE 2\n" + string.Concat(Enumerable.Repeat("0.5 0 1\n", 8))),
      var _ => File.ReadAllBytes(TestMusic.GetPath("low"))
    };

  private static object Read(string kind, byte[] content, string name)
    => kind switch {
      "model" => ModelLoader.Read(content, name),
      "image" => ImageLoader.Read(content, name),
      "font" => FontLoader.Read(content, name, 22),
      "sound" => SoundLoader.Read(content, name),
      "color table" => ColorTableLoader.Read(content, name),
      var _ => MusicLoader.Read(content, name)
    };
}
