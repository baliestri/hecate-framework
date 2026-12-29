// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Audio.Tests;

public sealed class AudioOptionsTests {
  [Fact]
  public void UsesDefaults()
    => Assert.Equal(new AudioOptions(1600, 900, null), AudioOptions.Parse([]));

  [Theory]
  [InlineData("audio.png", false)]
  [InlineData("audio.wav", true)]
  [InlineData("AUDIO.WAV", true)]
  public void TheFileTellsWhatToCapture(string file, bool isRecording) {
    var options = AudioOptions.Parse(["--size", "1920x1080", "--capture", file]);
    Assert.Equal(new AudioOptions(1920, 1080, file), options);
    Assert.Equal(isRecording, options.IsRecording);
  }

  [Theory]
  [InlineData("--capture", "audio.mp3")]
  [InlineData("--capture", "audio")]
  [InlineData("--size", "1920")]
  [InlineData("--size", "0x1080")]
  [InlineData("--capture")]
  [InlineData("--unknown")]
  public void RejectsInvalidArguments(params string[] arguments) {
    var error = Assert.Throws<FormatException>(() => AudioOptions.Parse(arguments));
    Assert.Contains(arguments[0], error.Message, StringComparison.Ordinal);
  }
}
