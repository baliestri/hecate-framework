// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Authentication.Tests;

public sealed class CommandTests : IDisposable {
  private const string PASSWORD = Loopback.PASSWORD;

  private readonly List<string> _answers = [];
  private readonly AuthenticationClient _client;
  private readonly ClientCommands _clientCommands;
  private readonly Loopback _loopback = new();
  private readonly ServerCommands _serverCommands;
  private int _saves;

  public CommandTests() {
    _client = _loopback.Open();
    _clientCommands = new ClientCommands(_client, _answers.Add);
    _serverCommands = new ServerCommands(_loopback.Server, () => _saves++, _answers.Add);
  }

  public void Dispose()
    => _loopback.Dispose();

  [Fact]
  public void SignsInAsksAndLeaves() {
    Assert.True(_clientCommands.Run($"  LOGIN  ana   {PASSWORD} "));
    _loopback.Until(() => _client.Name is not null);
    Assert.True(_clientCommands.Run("who"));
    _loopback.Until(() => _client.LastSignedIn is not null);
    Assert.True(_clientCommands.Run("logout"));
    _loopback.Until(() => !_client.HasCredential);
  }

  [Theory]
  [InlineData("login")]
  [InlineData("login ana")]
  [InlineData("login ana one two")]
  [InlineData("jump")]
  public void ExplainsWhatTheClientAccepts(string line) {
    Assert.True(_clientCommands.Run(line));
    Assert.Contains("login", Assert.Single(_answers), StringComparison.Ordinal);
    Assert.False(_client.HasCredential);
  }

  [Theory]
  [InlineData("add caio")]
  [InlineData("kick")]
  [InlineData("jump")]
  public void ExplainsWhatTheServerAccepts(string line) {
    Assert.True(_serverCommands.Run(line));
    Assert.Equal(ServerCommands.HELP, Assert.Single(_answers), StringComparer.Ordinal);
  }

  [Fact]
  public void AddsAndRemovesAccountsAndSavesThem() {
    Assert.True(_serverCommands.Run("add Caio Another-Password"));
    Assert.True(_loopback.Server.Accounts.Find("caio")!.Matches("Another-Password"));
    Assert.True(_serverCommands.Run("remove caio"));
    Assert.Null(_loopback.Server.Accounts.Find("caio"));
    Assert.Equal(["Added Caio.", "Removed caio."], _answers, StringComparer.Ordinal);
    Assert.Equal(2, _saves);
  }

  [Theory]
  [InlineData("add ana another-password", "There is already an account called ana.")]
  [InlineData("add a! another-password", "A name has 1 to 16 letters or digits.")]
  [InlineData("add caio short", "A password has 8 to 128 characters, without spaces.")]
  [InlineData("remove caio", "There is no account called caio.")]
  [InlineData("kick ana", "Nobody is in as ana.")]
  [InlineData("revoke ana", "ana has no session.")]
  public void SaysWhatItCannotDo(string line, string answer) {
    Assert.True(_serverCommands.Run(line));
    Assert.Equal(answer, Assert.Single(_answers), StringComparer.Ordinal);
    Assert.Equal(0, _saves);
  }

  [Fact]
  public void ListsTheAccountsAndWhoIsIn() {
    Assert.True(_serverCommands.Run("list"));
    _loopback.SignIn("bia");
    Assert.True(_serverCommands.Run("list"));
    _loopback.Server.Remove("ana");
    _loopback.Server.Remove("bia");
    Assert.True(_serverCommands.Run("list"));
    Assert.Equal(["Accounts: ana, bia. In now: nobody.", "Accounts: ana, bia. In now: bia.", "There are no accounts."],
      _answers, StringComparer.Ordinal);
  }

  [Fact]
  public void KicksAndRevokes() {
    var client = _loopback.SignIn("ana");
    Assert.True(_serverCommands.Run("kick ana"));
    _loopback.Until(() => client.Name is null);
    _loopback.Until(() => client.Name is not null);
    Assert.True(_serverCommands.Run("revoke ana"));
    _loopback.Until(() => client.LastRefusal == RefusalReason.InvalidTicket);
    Assert.Empty(_answers);
  }

  [Fact]
  public void GoesOnWhenTheAccountsCannotBeSaved() {
    var commands = new ServerCommands(_loopback.Server, () => throw new IOException("The disk is full."), _answers.Add);
    Assert.True(commands.Run("add caio another-password"));
    Assert.Equal(["Could not save the accounts: The disk is full.", "Added caio."], _answers, StringComparer.Ordinal);
  }

  [Fact]
  public void EndsTheProgram() {
    Assert.False(_clientCommands.Run("quit"));
    Assert.False(_serverCommands.Run("stop"));
    Assert.True(_clientCommands.Run(" "));
    Assert.True(_serverCommands.Run(""));
    Assert.Empty(_answers);
  }
}
