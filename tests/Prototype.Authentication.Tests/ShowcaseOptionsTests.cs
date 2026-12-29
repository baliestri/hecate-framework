// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Authentication.Tests;

public sealed class ShowcaseOptionsTests {
  [Fact]
  public void RunsTheTourWithoutArguments() {
    Assert.Equal(Mode.Tour, ShowcaseOptions.Parse([]).Mode);
    Assert.Equal(Mode.Tour, ShowcaseOptions.Parse(["tour"]).Mode);
  }

  [Fact]
  public void HasDefaults() {
    var options = ShowcaseOptions.Parse(["server"]);
    Assert.Equal("127.0.0.1", options.Address, StringComparer.Ordinal);
    Assert.Equal(47801, options.Port);
    Assert.Equal("artifacts/accounts.json", options.Accounts, StringComparer.Ordinal);
    Assert.Equal(new Uri("ws://127.0.0.1:47801"), ShowcaseOptions.Parse(["client"]).Server);
  }

  [Fact]
  public void ReadsTheOptionsOfEachMode() {
    var server = ShowcaseOptions.Parse(["server", "--address", "0.0.0.0", "--port", "0", "--accounts", "a.json"]);
    Assert.Equal(("0.0.0.0", 0, "a.json"), (server.Address, server.Port, server.Accounts));
    Assert.Equal(new Uri("wss://example.org"),
      ShowcaseOptions.Parse(["client", "--server", "wss://example.org"]).Server);
  }

  [Theory]
  [InlineData("jump")]
  [InlineData("server --port")]
  [InlineData("server --port -1")]
  [InlineData("server --port 70000")]
  [InlineData("server --address nowhere")]
  [InlineData("server --accounts ")]
  [InlineData("server --server ws://localhost")]
  [InlineData("client --port 1")]
  [InlineData("client --server http://localhost")]
  [InlineData("tour --port 1")]
  public void RefusesWhatItDoesNotUnderstand(string line)
    => Assert.Throws<FormatException>(() => ShowcaseOptions.Parse(line.Split(' ')));
}
