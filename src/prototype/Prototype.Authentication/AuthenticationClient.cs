// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Prototype.Authentication.Messages;
using Sylphie.Network;

namespace Prototype.Authentication;

/// <summary>Signs in to a server, and comes back without the password. It has no thread of its own.</summary>
/// <remarks>It only connects while there is someone to sign in, so who is typing is not dropped.</remarks>
/// <param name="server">Address of the server, such as <c>ws://127.0.0.1:47801</c>.</param>
/// <param name="options">Limits of the connection, and how long to wait before trying again.</param>
/// <param name="write">Receives what to tell the player.</param>
public sealed class AuthenticationClient(Uri server, NetworkOptions options, Action<string> write) : IDisposable {
  private Connection? _connection;
  private ConnectionFailure _explained;
  private bool _isLeaving;
  private string _login = "";
  private NetworkClient? _network;
  private string? _password;
  private string? _ticket;

  /// <summary>Version that the client says to speak.</summary>
  public uint Version { get; init; } = AuthenticationProtocol.VERSION;

  /// <summary>Name of the account while the server has the client in, or null.</summary>
  public string? Name { get; private set; }

  /// <summary>Whether there is a password or a ticket to use, and so a connection or an attempt.</summary>
  public bool HasCredential => _network is not null;

  /// <summary>Whether the password is still in memory, which is until the server accepts it.</summary>
  public bool HoldsPassword => _password is not null;

  /// <summary>Why the server did not want this client, or null. Cleared by the next sign in.</summary>
  public RefusalReason? LastRefusal { get; private set; }

  /// <summary>Who was in when the server was last asked, or null before the first answer.</summary>
  public IReadOnlyList<string>? LastSignedIn { get; private set; }

  /// <summary>Why the last attempt to connect failed, or None.</summary>
  public ConnectionFailure LastFailure => _network?.LastFailure ?? ConnectionFailure.None;

  /// <summary>Closes the connection. The server keeps the session for a while.</summary>
  public void Dispose()
    => Forget();

  /// <summary>Connects and signs in with a password.</summary>
  /// <returns>False when it does not even try, which is explained.</returns>
  public bool Login(string name, string password) {
    ArgumentNullException.ThrowIfNull(name);
    ArgumentNullException.ThrowIfNull(password);
    if (Explain(name, password) is { } problem) {
      write(problem);
      return false;
    }

    (_login, _password, LastRefusal) = (name, password, null);
    _network = new NetworkClient(server, AuthenticationProtocol.CreateCatalog(), options);
    return true;
  }

  /// <summary>Ends the session.</summary>
  /// <returns>False when there is none.</returns>
  public bool Logout() {
    if (_network is null) {
      write("You are not signed in.");
      return false;
    }

    // Disposing right away could drop the message. The server closes after it reads it.
    if (Name is not null &&
        _connection is not null) {
      _connection.Send(new Logout());
      _isLeaving = true;
    }
    else {
      Forget();
      write("You left.");
    }

    return true;
  }

  /// <summary>Asks who is in. The answer comes to <see cref="LastSignedIn" />.</summary>
  /// <returns>False when the client is not in.</returns>
  public bool AskWho() {
    if (Name is null ||
        _connection is null) {
      write("Sign in first.");
      return false;
    }

    _connection.Send(new AskWho());
    return true;
  }

  /// <summary>Handles what arrived, and tells why there is no connection.</summary>
  public void Update() {
    // A refusal disposes the connection while its events are read.
    while (_network is { } network &&
           network.TryRead(out var item))
      switch (item.Kind) {
        case NetworkEventKind.Connected:
          _connection = item.Connection;
          item.Connection.Send(_ticket is null
            ? new Login(Version, _login, _password!)
            : new Resume(Version, _ticket));
          break;
        case NetworkEventKind.Message:
          Handle(item.Connection, item.Message!);
          break;
        case NetworkEventKind.Disconnected:
          Leave(item.Connection);
          break;
      }

    // Every attempt may fail for the same reason, which is told once.
    var failure = LastFailure;
    if (failure == _explained) { return; }

    _explained = failure;
    if (failure != ConnectionFailure.None) { write($"Could not connect: {failure}. Trying again."); }
  }

  private string? Explain(string name, string password) {
    if (_network is not null) { return "You are already signing in or in. Use logout first."; }

    if (!Accounts.IsName(name)) {
      return string.Create(CultureInfo.InvariantCulture,
        $"A name has 1 to {Accounts.LONGEST_NAME} letters or digits.");
    }

    if (!Accounts.IsPassword(password)) {
      return string.Create(CultureInfo.InvariantCulture,
        $"A password has {Accounts.SHORTEST_PASSWORD} to {Accounts.LONGEST_PASSWORD} characters, without spaces.");
    }

    return string.Equals(server.Scheme, Uri.UriSchemeWs, StringComparison.Ordinal) && !server.IsLoopback
      ? "A password does not travel over ws:// to another computer. Use an address with wss://."
      : null;
  }

  private void Handle(Connection connection, IMessage message) {
    switch (message) {
      case Accepted accepted:
        var isBack = _ticket is not null;
        (_password, _ticket, Name) = (null, accepted.Ticket, accepted.Name);
        write(isBack ? $"Back in as {Name}." : $"Signed in as {Name}.");
        break;
      case SignedIn signedIn:
        LastSignedIn = signedIn.Names;
        write($"In now: {string.Join(", ", signedIn.Names)}.");
        break;
      case Refused refused:
        LastRefusal = refused.Reason;
        // Another attempt with the same credential would have the same answer.
        Forget();
        write(Describe(refused.Reason));
        break;
      default:
        connection.Close(DisconnectReason.InvalidData);
        break;
    }
  }

  private void Leave(Connection connection) {
    (_connection, Name) = (null, null);
    if (_isLeaving) {
      Forget();
      write("You left.");
    }
    else { write($"The connection ended: {connection.Reason}. Trying again."); }
  }

  private void Forget() {
    _network?.Dispose();
    (_network, _connection, _password, _ticket, Name) = (null, null, null, null, null);
    (_isLeaving, _explained) = (false, ConnectionFailure.None);
  }

  private static string Describe(RefusalReason reason)
    => reason switch {
      RefusalReason.WrongCredentials => "Wrong name or password.",
      RefusalReason.Blocked => "Too many attempts with this name. Wait a moment.",
      RefusalReason.InvalidTicket => "The session is over. Sign in again with the password.",
      RefusalReason.WrongVersion => "The server speaks another version.",
      var _ => "This account signed in somewhere else."
    };
}
