// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Net;
using Sylphie.Network;

namespace Prototype.Network;

/// <summary>Runs a server and its clients in one process, and checks each thing that it tells.</summary>
/// <param name="write">Receives the lines, which are always the same when everything works.</param>
/// <param name="patience">Longest time to wait for each thing.</param>
public sealed class Tour(Action<string> write, TimeSpan patience) {
  /// <summary>Connections that the last server accepts.</summary>
  private const int PLACES = 2;

  private readonly static TimeSpan _idleTimeout = TimeSpan.FromSeconds(1);

  private readonly static NetworkOptions _clientOptions = new() {
    RetryDelay = TimeSpan.FromMilliseconds(100), PingInterval = TimeSpan.FromMilliseconds(200)
  };

  private readonly List<CounterClient> _clients = [];
  private readonly List<string> _said = [];
  private CounterServer? _server;

  /// <summary>Runs every part until one fails, and returns whether none did.</summary>
  public bool Run() {
    try {
      _server = OpenServer(new IPEndPoint(IPAddress.Loopback, 0), PLACES * 2);
      var (first, second) = (Open(), Open());
      var isRight = Join(first, second) &&
                    ChangeCounter(first, second) &&
                    Stay(first, second) &&
                    End() &&
                    Fall(first, second) &&
                    Fill(first, second);
      if (isRight) { write("Everything went as expected."); }

      return isRight;
    }
    finally {
      foreach (var client in _clients) client.Dispose();

      _server?.Dispose();
    }
  }

  private bool Join(CounterClient first, CounterClient second) {
    write("Joining");
    if (!Check("Two clients join, and each one gets a number",
          () => first.Player is not null && second.Player is not null && first.Player != second.Player)) {
      return false;
    }

    var other = Open(CounterProtocol.VERSION + 1);
    return Check("A client that speaks another version is refused", () => other.Refusal is not null) &&
           Say($"It was told: {other.Refusal}") &&
           Leave(other);
  }

  private bool ChangeCounter(CounterClient first, CounterClient second) {
    write("Changing the counter");
    first.Add(5);
    second.Add(-2);
    const int EXPECTED = Counter.START + 5 - 2;
    if (!Check($"One adds 5, the other takes 2, and both see {EXPECTED}",
          () => first.Value == EXPECTED && second.Value == EXPECTED)) { return false; }

    first.Add(CounterProtocol.LARGEST_ADD);
    return Check($"One adds {CounterProtocol.LARGEST_ADD}, and the server stops at {Counter.MAXIMUM}",
      () => first.Value == Counter.MAXIMUM && second.Value == Counter.MAXIMUM);
  }

  private bool Stay(CounterClient first, CounterClient second) {
    write("Staying");
    var (player, start) = (first.Player, Stopwatch.GetTimestamp());
    return Check("Both know how long an answer takes", () => first.Latency is not null && second.Latency is not null) &&
           Check("The pings keep a client that asks for nothing",
             () => first.Player == player && Stopwatch.GetElapsedTime(start) > _idleTimeout * 1.5);
  }

  private bool End() {
    write("Ending");
    var silent = Open(options: _clientOptions with { PingInterval = Timeout.InfiniteTimeSpan });
    if (!Check("A client that never pings joins", () => silent.Player is not null)) { return false; }

    var quiet = silent.Player!.Value;
    if (!Check("It is gone after a while", () => HasLeft(quiet, DisconnectReason.TimedOut))) { return false; }

    Leave(silent);
    var invalid = Open();
    if (!Check("Another one joins", () => invalid.Player is not null)) { return false; }

    var before = invalid.Player!.Value;
    invalid.Add(CounterProtocol.LARGEST_ADD + 1);
    if (!Check("It sends invalid data, and the server closes the connection",
          () => HasLeft(before, DisconnectReason.InvalidData))) { return false; }

    // The client may take a moment to notice, and has the old number until then.
    if (!Check("It comes back by itself, with another number",
          () => invalid.Player is { } current && current != before)) { return false; }

    var after = invalid.Player!.Value;
    Leave(invalid);
    return Check("It leaves, and the server knows", () => HasLeft(after, DisconnectReason.Closed));
  }

  private bool Fall(CounterClient first, CounterClient second) {
    write("Falling");
    var endPoint = _server!.EndPoint;
    _server.Dispose();
    _server = null;
    if (!Check("The server is gone, and both clients notice", () => first.Player is null && second.Player is null) ||
        !Check("Both know that nobody is there",
          () => first.LastFailure == ConnectionFailure.Unreachable &&
                second.LastFailure == ConnectionFailure.Unreachable)) { return false; }

    _server = OpenServer(endPoint, PLACES);
    return Check($"Another one takes its place, and both come back to {Counter.START}",
      () => first.Value == Counter.START && second.Value == Counter.START);
  }

  private bool Fill(CounterClient first, CounterClient second) {
    write("Filling");
    var third = Open();
    return Check("The server has two places, so a third client is refused",
             () => third.LastFailure == ConnectionFailure.Refused) &&
           Leave(second) &&
           Check("One leaves, and the third takes its place",
             () => third.Player is not null && first.Player is not null);
  }

  private CounterServer OpenServer(IPEndPoint endPoint, int places)
    => new(endPoint, new NetworkOptions { IdleTimeout = _idleTimeout, MaximumConnections = places }, _said.Add);

  private CounterClient Open(uint version = CounterProtocol.VERSION, NetworkOptions? options = null) {
    var address = new Uri($"ws://{_server!.EndPoint}");
    var client = new CounterClient(address, options ?? _clientOptions, _ => { }) { Version = version };
    _clients.Add(client);
    return client;
  }

  private bool Leave(CounterClient client) {
    _clients.Remove(client);
    client.Dispose();
    return true;
  }

  private bool HasLeft(int player, DisconnectReason reason)
    => _said.Contains($"Player {player} left: {reason}.", StringComparer.Ordinal);

  private bool Say(string line) {
    write($"          {line}");
    return true;
  }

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
