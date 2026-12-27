// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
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
    => Assert.Equal(new ShowcaseOptions(mode, "127.0.0.1", ShowcaseOptions.DEFAULT_PORT, CounterProtocol.VERSION),
      ShowcaseOptions.Parse([name]));

  [Fact]
  public void ReadsEveryOption() {
    Assert.Equal(new ShowcaseOptions(Mode.Client, "example.org", 5000, 2),
      ShowcaseOptions.Parse(["client", "--address", "example.org", "--port", "5000", "--version", "2"]));
    Assert.Equal(new ShowcaseOptions(Mode.Server, "0.0.0.0", 0, CounterProtocol.VERSION),
      ShowcaseOptions.Parse(["server", "--address", "0.0.0.0", "--port", "0"]));
  }

  [Theory]
  [InlineData("other", "other")]
  [InlineData("--address", "server", "--address", "example.org")]
  [InlineData("--port", "server", "--port", "65536")]
  [InlineData("--port", "client", "--port", "0")]
  [InlineData("--port", "client", "--port", "-1")]
  [InlineData("--version", "client", "--version", "x")]
  [InlineData("--version", "server", "--version", "2")]
  [InlineData("--port", "client", "--port")]
  [InlineData("--port", "tour", "--port", "5000")]
  [InlineData("--address", "tour", "--address", "127.0.0.1")]
  [InlineData("--unknown", "client", "--unknown", "1")]
  public void RejectsInvalidArguments(string expected, params string[] arguments) {
    var error = Assert.Throws<FormatException>(() => ShowcaseOptions.Parse(arguments));
    Assert.Contains(expected, error.Message, StringComparison.Ordinal);
  }
}
