// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Net;
using Prototype.Authentication.Messages;
using Sylphie.Network;

namespace Prototype.Authentication;

/// <summary>Runs a server and its clients in one process, and checks each thing that it tells.</summary>
/// <param name="write">Receives the lines, which are always the same when everything works.</param>
/// <param name="patience">Longest time to wait for each thing.</param>
public sealed class Tour(Action<string> write, TimeSpan patience) {
  private const string PASSWORD = "correct-horse";
  private const string WRONG = "wrong-password";

  /// <summary>Few, so that the tour is quick. A real server uses the default.</summary>
  private const int ITERATIONS = 1000;

  private readonly static TimeSpan _deadline = TimeSpan.FromMilliseconds(500);

  private readonly static NetworkOptions _clientOptions = new() {
    RetryDelay = TimeSpan.FromMilliseconds(100), PingInterval = TimeSpan.FromMilliseconds(200)
  };

  private readonly List<AuthenticationClient> _clients = [];
  private readonly List<NetworkClient> _strangers = [];
  private string _file = "";
  private AuthenticationServer? _server;

  /// <summary>Runs every part until one fails, and returns whether none did.</summary>
  public bool Run() {
    var directory = Directory.CreateTempSubdirectory("sylphie-authentication-");
    try {
      _file = Path.Combine(directory.FullName, "accounts.json");
      var accounts = new Accounts(ITERATIONS);
      foreach (var name in new[] { "ana", "bia", "caio" }) accounts.Add(name, PASSWORD);

      AccountFile.Save(_file, accounts.All);
      _server = OpenServer(new IPEndPoint(IPAddress.Loopback, 0));
      var ana = Open();
      var isRight = SignIn(ana) &&
                    Wait(ana) &&
                    ComeBack(ana) &&
                    Replace() &&
                    Restart();
      if (isRight) { write("Everything went as expected."); }

      return isRight;
    }
    finally {
      foreach (var client in _clients) client.Dispose();

      foreach (var stranger in _strangers) stranger.Dispose();

      _server?.Dispose();
      directory.Delete(true);
    }
  }

  private bool SignIn(AuthenticationClient ana) {
    write("Signing in");
    ana.Login("ana", PASSWORD);
    if (!Check("Ana signs in with the password, which leaves the memory",
          () => ana is { Name: "ana", HoldsPassword: false })) {
      return false;
    }

    var (wrong, unknown) = (Open(), Open());
    wrong.Login("bia", WRONG);
    unknown.Login("nobody", PASSWORD);
    if (!Check("A wrong password and a name without an account get the same answer",
          () => wrong.LastRefusal == RefusalReason.WrongCredentials &&
                unknown.LastRefusal == RefusalReason.WrongCredentials)) { return false; }

    var guesser = Open();
    var guesses = 0;
    if (!Check("Five guesses at caio are refused", () =>
        {
          if (guesser.HasCredential) { return false; }

          if (guesses == Attempts.LIMIT) { return true; }

          guesser.Login("caio", WRONG);
          guesses++;
          return false;
        })) { return false; }

    guesser.Login("caio", PASSWORD);
    return Check("After that, the name is blocked, even with the right password",
      () => guesser.LastRefusal == RefusalReason.Blocked);
  }

  private bool Wait(AuthenticationClient ana) {
    write("Waiting");
    Connect(null);
    if (!Check("Who says nothing is closed after a while", () => _server!.LastReason == DisconnectReason.TimedOut)) {
      return false;
    }

    Connect(new AskWho());
    if (!Check("Who asks before signing in is closed", () => _server!.LastReason == DisconnectReason.InvalidData)) {
      return false;
    }

    ana.AskWho();
    return Check("Who is in may ask who else is", () => ana.LastSignedIn is ["ana"]);
  }

  private bool ComeBack(AuthenticationClient ana) {
    write("Coming back");
    _server!.Kick("ana");
    if (!Check("A kick takes Ana out", () => ana.Name is null) ||
        !Check("The ticket brings Ana back without the password", () => ana is { Name: "ana", HoldsPassword: false })) {
      return false;
    }

    _server.Revoke("ana");
    return Check("After a revoke, the server wants the password",
      () => ana is { LastRefusal: RefusalReason.InvalidTicket, HasCredential: false });
  }

  private bool Replace() {
    write("Replacing");
    var first = Open();
    first.Login("bia", PASSWORD);
    if (!Check("Bia signs in", () => first.Name is not null)) { return false; }

    var second = Open();
    second.Login("bia", PASSWORD);
    if (!Check("Bia signs in again, and the first one is told and does not come back",
          () => second.Name is not null && first is { LastRefusal: RefusalReason.Replaced, HasCredential: false })) {
      return false;
    }

    second.Logout();
    return Check("Who logs out is gone", () => !second.HasCredential && _server!.SignedIn.Count == 0);
  }

  private bool Restart() {
    write("Restarting");
    var client = Open();
    client.Login("ana", PASSWORD);
    if (!Check("Ana signs in", () => client.Name is not null)) { return false; }

    var endPoint = _server!.EndPoint;
    _server.Dispose();
    _server = null;
    if (!Check("The server is gone, and Ana notices",
          () => client.LastFailure == ConnectionFailure.Unreachable)) { return false; }

    _server = OpenServer(endPoint);
    if (!Check("Another one takes its place, and does not know the ticket",
          () => client.LastRefusal == RefusalReason.InvalidTicket)) { return false; }

    client.Login("ana", PASSWORD);
    return Check("The account is still there, and the password works", () => client.Name is not null);
  }

  private AuthenticationServer OpenServer(IPEndPoint endPoint)
    => new(endPoint, new NetworkOptions(), new Accounts(ITERATIONS, AccountFile.Load(_file)), _ => { }) {
      Deadline = _deadline
    };

  private AuthenticationClient Open() {
    var client = new AuthenticationClient(Address(), _clientOptions, _ => { });
    _clients.Add(client);
    return client;
  }

  /// <summary>Opens a connection that skips the rules of the client.</summary>
  private void Connect(IMessage? first) {
    var options = new NetworkOptions { RetryDelay = TimeSpan.FromHours(1) };
    var stranger = new NetworkClient(Address(), AuthenticationProtocol.CreateCatalog(), options);
    _strangers.Add(stranger);
    var start = Stopwatch.GetTimestamp();
    while (first is not null &&
           Stopwatch.GetElapsedTime(start) < patience) {
      if (stranger.TryRead(out var item)) {
        item.Connection.Send(first);
        return;
      }

      Thread.Sleep(1);
    }
  }

  private Uri Address()
    => new($"ws://{_server!.EndPoint}");

  /// <summary>Updates everything until something is true, and tells whether it was in time.</summary>
  private bool Check(string what, Func<bool> condition) {
    var start = Stopwatch.GetTimestamp();
    var previous = start;
    while (!condition()) {
      if (Stopwatch.GetElapsedTime(start) >= patience) {
        write($"  FAILED  {what}");
        return false;
      }

      Thread.Sleep(1);
      var now = Stopwatch.GetTimestamp();
      var seconds = Stopwatch.GetElapsedTime(previous, now).TotalSeconds;
      previous = now;
      _server?.Update(seconds);
      foreach (var client in _clients) client.Update();
    }

    write($"  ok      {what}");
    return true;
  }
}
