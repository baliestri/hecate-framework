// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Network;

namespace Prototype.Network.Tests;

public sealed class CommandTests : IDisposable {
  private readonly List<string> _answers = [];
  private readonly CounterClient _client;
  private readonly ClientCommands _clientCommands;
  private readonly Loopback _loopback = new();
  private readonly ServerCommands _serverCommands;

  public CommandTests() {
    _client = _loopback.Join();
    _clientCommands = new ClientCommands(_client, _answers.Add);
    _serverCommands = new ServerCommands(_loopback.Server, _answers.Add);
  }

  public void Dispose()
    => _loopback.Dispose();

  [Theory]
  [InlineData("add 5", 5)]
  [InlineData("  ADD   -7 ", -7)]
  public void AddsToTheCounter(string line, int amount) {
    Assert.True(_clientCommands.Run(line));
    _loopback.Until(() => _client.Value == Counter.START + amount);
    Assert.Empty(_answers);
  }

  [Theory]
  [InlineData("add")]
  [InlineData("add x")]
  [InlineData("add 0")]
  [InlineData("add 51")]
  [InlineData("add 1 2")]
  [InlineData("jump")]
  public void ExplainsWhatTheClientAccepts(string line) {
    Assert.True(_clientCommands.Run(line));
    Assert.Contains("add", Assert.Single(_answers), StringComparison.Ordinal);
    Assert.Equal(Counter.START, _client.Value);
  }

  [Fact]
  public void AnEmptyLineDoesNothing() {
    Assert.True(_clientCommands.Run(" "));
    Assert.True(_serverCommands.Run(""));
    Assert.Empty(_answers);
  }

  [Fact]
  public void ShowsThePing() {
    _loopback.Until(() => _client.Latency is not null);
    Assert.True(_clientCommands.Run("ping"));
    Assert.Matches(@"^The ping is \d+\.\d ms\.$", Assert.Single(_answers));
  }

  [Fact]
  public void ExplainsThatThereIsNoOneToAsk() {
    _loopback.Server.Dispose();
    _loopback.Until(() => _client.LastFailure == ConnectionFailure.Unreachable, false);
    Assert.True(_clientCommands.Run("add 5"));
    Assert.True(_clientCommands.Run("ping"));
    Assert.Matches("^There is no one to ask now\\. The client is (Waiting|Connecting)\\.$", _answers[0]);
    Assert.Equal("There is no ping yet.", _answers[1]);
  }

  [Fact]
  public void SendsInvalidData() {
    Assert.True(_clientCommands.Run("bad"));
    _loopback.Until(() => _loopback.Server.LastReason == DisconnectReason.InvalidData);
  }

  [Fact]
  public void EndsTheProgram() {
    Assert.False(_clientCommands.Run("quit"));
    Assert.False(_serverCommands.Run("stop"));
    Assert.True(_serverCommands.Run("quit"));
    Assert.Single(_answers);
  }

  [Fact]
  public void KicksAPlayer() {
    var player = _client.Player;
    Assert.True(_serverCommands.Run($"kick {player}"));
    Assert.Empty(_answers);
    _loopback.Until(() => _client.Player is not null && _client.Player != player);
    Assert.True(_serverCommands.Run("kick 999"));
    Assert.Equal("There is no player 999.", Assert.Single(_answers));
  }

  [Theory]
  [InlineData("kick")]
  [InlineData("kick one")]
  public void ExplainsWhatTheServerAccepts(string line) {
    Assert.True(_serverCommands.Run(line));
    Assert.Contains("kick", Assert.Single(_answers), StringComparison.Ordinal);
  }
}
