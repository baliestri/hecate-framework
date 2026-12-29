// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Network.Tests;

public sealed class ShowcaseOptionsTests {
  [Fact]
  public void RunsTheTourWithoutArguments() {
    Assert.Equal(Mode.Tour, ShowcaseOptions.Parse([]).Mode);
    Assert.Equal(Mode.Tour, ShowcaseOptions.Parse(["tour"]).Mode);
  }

  [Theory]
  [InlineData("server", Mode.Server)]
  [InlineData("client", Mode.Client)]
  public void UsesDefaults(string name, Mode mode)
    => Assert.Equal(
      new ShowcaseOptions(mode, "127.0.0.1", ShowcaseOptions.DEFAULT_PORT, new Uri("ws://127.0.0.1:47800"),
        CounterProtocol.VERSION), ShowcaseOptions.Parse([name]));

  [Fact]
  public void ReadsEveryOption() {
    var client = ShowcaseOptions.Parse(["client", "--server", "wss://example.org/play", "--version", "3"]);
    Assert.Equal((new Uri("wss://example.org/play"), 3u), (client.Server, client.Version));
    var server = ShowcaseOptions.Parse(["server", "--address", "0.0.0.0", "--port", "0"]);
    Assert.Equal(("0.0.0.0", 0), (server.Address, server.Port));
  }

  [Theory]
  [InlineData("other", "other")]
  [InlineData("--address", "server", "--address", "example.org")]
  [InlineData("--port", "server", "--port", "65536")]
  [InlineData("--port", "server", "--port", "-1")]
  [InlineData("--port", "server", "--port")]
  [InlineData("--port", "client", "--port", "5000")]
  [InlineData("--address", "client", "--address", "127.0.0.1")]
  [InlineData("--server", "client", "--server", "example.org")]
  [InlineData("--server", "client", "--server", "example.org:5000")]
  [InlineData("--server", "client", "--server", "https://example.org")]
  [InlineData("--server", "client", "--server", "/play")]
  [InlineData("--server", "server", "--server", "ws://127.0.0.1")]
  [InlineData("--version", "client", "--version", "x")]
  [InlineData("--version", "server", "--version", "2")]
  [InlineData("--port", "tour", "--port", "5000")]
  [InlineData("--address", "tour", "--address", "127.0.0.1")]
  [InlineData("--unknown", "client", "--unknown", "1")]
  public void RejectsInvalidArguments(string expected, params string[] arguments) {
    var error = Assert.Throws<FormatException>(() => ShowcaseOptions.Parse(arguments));
    Assert.Contains(expected, error.Message, StringComparison.Ordinal);
  }
}
