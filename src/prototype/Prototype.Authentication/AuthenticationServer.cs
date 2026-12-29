// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Net;
using System.Net.Sockets;
using Prototype.Authentication.Messages;
using Sylphie.Network;

namespace Prototype.Authentication;

/// <summary>Lets in only who knows the password of an account. It has no thread of its own.</summary>
/// <remarks>Only the check of a password runs elsewhere, because it is slow on purpose.</remarks>
public sealed class AuthenticationServer : IDisposable {
  /// <summary>Passwords checked at the same time. The others wait, and are dropped if their connection goes.</summary>
  public const int MAXIMUM_CHECKS = 4;

  /// <summary>Time that a connection has to send a password or a ticket when no other is given.</summary>
  public readonly static TimeSpan DefaultDeadline = TimeSpan.FromSeconds(5);

  private readonly Attempts _attempts = new();
  private readonly List<Task> _checks = [];
  private readonly int _eventLimit;
  private readonly NetworkServer _network;
  private readonly Dictionary<string, Peer> _online = new(StringComparer.OrdinalIgnoreCase);
  private readonly Dictionary<int, Peer> _peers = [];
  private readonly Sessions _sessions = new();
  private readonly Queue<Peer> _waiting = [];
  private readonly Action<string> _write;
  private TimeSpan _now;

  /// <summary>Starts listening. Port zero uses any free port.</summary>
  /// <param name="endPoint">Address and port to listen on.</param>
  /// <param name="options">Limits of the connections.</param>
  /// <param name="accounts">Who may come in.</param>
  /// <param name="write">Receives what to tell the person who runs the server. It never has a secret.</param>
  /// <exception cref="SocketException">The address is in use or is not of this computer.</exception>
  public AuthenticationServer(IPEndPoint endPoint, NetworkOptions options, Accounts accounts, Action<string> write) {
    ArgumentNullException.ThrowIfNull(options);
    ArgumentNullException.ThrowIfNull(accounts);
    (Accounts, _write, _eventLimit) = (accounts, write, options.EventLimit);
    _network = new NetworkServer(endPoint, AuthenticationProtocol.CreateCatalog(), options);
  }

  /// <summary>Time that a connection has to send a password or a ticket.</summary>
  public TimeSpan Deadline { get; init; } = DefaultDeadline;

  /// <summary>Checks a password, outside the loop. Tests replace it to control when it ends.</summary>
  public Func<Account, string, bool> Matches { get; init; } = static (account, password) => account.Matches(password);

  /// <summary>Who may come in. Remove an account with <see cref="Remove" />, which also ends its session.</summary>
  public Accounts Accounts { get; }

  /// <summary>Address in use, with the real port when the requested one was zero.</summary>
  public IPEndPoint EndPoint => _network.EndPoint;

  /// <summary>Names of who is in, in order.</summary>
  public IReadOnlyList<string> SignedIn => [.. _online.Keys.Order(StringComparer.OrdinalIgnoreCase)];

  /// <summary>Why the last connection ended, or None before the first end.</summary>
  public DisconnectReason LastReason { get; private set; }

  /// <summary>Closes every connection and stops listening. The sessions end with it.</summary>
  public void Dispose()
    => _network.Dispose();

  /// <summary>Handles what arrived, what was checked, and who took too long.</summary>
  /// <param name="seconds">Time since the previous call.</param>
  public void Update(double seconds) {
    _now += TimeSpan.FromSeconds(seconds);
    // The limit keeps clients that never stop sending from holding the loop forever.
    for (var read = 0; read < _eventLimit && _network.TryRead(out var item); read++)
      switch (item.Kind) {
        case NetworkEventKind.Connected:
          _peers.Add(item.Connection.Id, new Peer(item.Connection, _now));
          break;
        case NetworkEventKind.Message:
          Handle(item.Connection, item.Message!);
          break;
        case NetworkEventKind.Disconnected:
          Leave(item.Connection);
          break;
      }

    FinishChecks();
    StartChecks();
    CloseLate();
  }

  /// <summary>Closes the connection of who is in, which may come back with its ticket.</summary>
  /// <returns>False when nobody is in with this name.</returns>
  public bool Kick(string name) {
    if (!_online.TryGetValue(name, out var peer)) { return false; }

    Forget(peer);
    _sessions.Disconnect(name, _now);
    peer.Connection.Close();
    return true;
  }

  /// <summary>Ends the session of a name, so that only its password brings it back.</summary>
  /// <returns>False when there is no session.</returns>
  public bool Revoke(string name) {
    var hasSession = _sessions.Close(name);
    if (_online.TryGetValue(name, out var peer)) {
      Forget(peer);
      peer.Connection.Close();
    }

    return hasSession;
  }

  /// <summary>Removes an account and ends its session.</summary>
  /// <returns>False when there is no such account.</returns>
  public bool Remove(string name) {
    Revoke(name);
    return Accounts.Remove(name);
  }

  private void Handle(Connection connection, IMessage message) {
    // A connection that was already dropped may still have messages in the queue.
    if (!_peers.TryGetValue(connection.Id, out var peer)) { return; }

    switch (message) {
      case Login login when peer is { Name: null, Login: null }:
        Receive(peer, login);
        break;
      case Resume resume when peer is { Name: null, Login: null }:
        Receive(peer, resume);
        break;
      case AskWho when peer.Name is not null:
        connection.Send(new SignedIn(SignedIn));
        break;
      case Logout when peer.Name is not null:
        _write($"{peer.Name} signed out.");
        _sessions.Close(peer.Name);
        Forget(peer);
        connection.Finish();
        break;
      default:
        Drop(peer);
        connection.Close(DisconnectReason.InvalidData);
        break;
    }
  }

  private void Receive(Peer peer, Login login) {
    if (login.Version != AuthenticationProtocol.VERSION) { Refuse(peer, login.Name, RefusalReason.WrongVersion); }
    else if (!_attempts.TryStart(login.Name, _now)) { Refuse(peer, login.Name, RefusalReason.Blocked); }
    else {
      (peer.Login, peer.Account) = (login, Accounts.FindOrDecoy(login.Name));
      _waiting.Enqueue(peer);
    }
  }

  private void Receive(Peer peer, Resume resume) {
    if (resume.Version != AuthenticationProtocol.VERSION) {
      Refuse(peer, "a ticket", RefusalReason.WrongVersion);
      return;
    }

    if (_sessions.Resume(resume.Ticket, _now) is not { } name) {
      Refuse(peer, "a ticket", RefusalReason.InvalidTicket);
      return;
    }

    // The old connection may have fallen without the server noticing.
    if (_online.TryGetValue(name, out var old)) {
      Forget(old);
      old.Connection.Close();
    }

    _write($"{name} came back.");
    Admit(peer, name, resume.Ticket);
  }

  private void Admit(Peer peer, string name, string ticket) {
    _online[name] = peer;
    (peer.Name, peer.Login, peer.Account, peer.Check) = (name, null, null, null);
    peer.Connection.Send(new Accepted(name, ticket));
  }

  private void Refuse(Peer peer, string who, RefusalReason reason) {
    _write($"Refused {who}: {reason}.");
    Forget(peer);
    peer.Connection.Send(new Refused(reason));
    // Close would drop the explanation.
    peer.Connection.Finish();
  }

  private void Leave(Connection connection) {
    LastReason = connection.Reason;
    if (!_peers.TryGetValue(connection.Id, out var peer)) { return; }

    if (peer.Name is not null) { _write($"{peer.Name} lost the connection: {connection.Reason}."); }

    Drop(peer);
  }

  /// <summary>Forgets a connection, and starts to count the time of its session.</summary>
  private void Drop(Peer peer) {
    if (peer.Name is not null) { _sessions.Disconnect(peer.Name, _now); }

    Forget(peer);
  }

  /// <summary>Forgets a connection, and leaves its session as it is.</summary>
  private void Forget(Peer peer) {
    _peers.Remove(peer.Connection.Id);
    if (peer.Name is not null) { _online.Remove(peer.Name); }
  }

  private void FinishChecks() {
    _checks.RemoveAll(check => check.IsCompleted);
    foreach (var peer in _peers.Values.Where(peer => peer.Check is { IsCompleted: true }).ToArray()) {
      var (name, account) = (peer.Login!.Name, peer.Account!);
      // The connection may have ended, and the account may be gone, while the password was checked.
      if (peer.Connection.Reason != DisconnectReason.None) { continue; }

      if (peer.Check is not { IsCompletedSuccessfully: true, Result: true } ||
          !ReferenceEquals(Accounts.Find(name), account)) {
        Refuse(peer, name, RefusalReason.WrongCredentials);
        continue;
      }

      _attempts.Succeed(name);
      if (_online.TryGetValue(account.Name, out var old)) {
        Forget(old);
        old.Connection.Send(new Refused(RefusalReason.Replaced));
        old.Connection.Finish();
      }

      _write($"{account.Name} signed in.");
      Admit(peer, account.Name, _sessions.Open(account.Name));
    }
  }

  private void StartChecks() {
    while (_checks.Count < MAXIMUM_CHECKS &&
           _waiting.TryDequeue(out var peer)) {
      // Who left while waiting costs nothing.
      if (!_peers.ContainsKey(peer.Connection.Id)) { continue; }

      var (matches, account, password) = (Matches, peer.Account!, peer.Login!.Password);
      peer.Check = Task.Run(() => matches(account, password));
      _checks.Add(peer.Check);
    }
  }

  private void CloseLate() {
    foreach (var peer in _peers.Values
               .Where(peer => peer is { Name: null, Login: null } && _now - peer.Since >= Deadline)
               .ToArray()) {
      _write("Closed a connection that did not sign in in time.");
      Forget(peer);
      peer.Connection.Close(DisconnectReason.TimedOut);
    }
  }

  /// <summary>One connection, and how far it got.</summary>
  private sealed class Peer(Connection connection, TimeSpan since) {
    public Connection Connection { get; } = connection;
    public TimeSpan Since { get; } = since;

    /// <summary>What it sent, while the password waits to be checked or is being checked.</summary>
    public Login? Login { get; set; }

    public Account? Account { get; set; }
    public Task<bool>? Check { get; set; }

    /// <summary>Name of who is in, or null before that.</summary>
    public string? Name { get; set; }
  }
}
