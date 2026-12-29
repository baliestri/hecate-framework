// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Security.Cryptography;

namespace Prototype.Authentication;

/// <summary>Who may come back without the password. There is one session for each name, only in memory.</summary>
public sealed class Sessions {
  /// <summary>Random bytes of a ticket.</summary>
  private const int TICKET_SIZE = 32;

  /// <summary>How long a ticket lasts after its connection drops.</summary>
  public readonly static TimeSpan Grace = TimeSpan.FromMinutes(10);

  private readonly Dictionary<string, Session> _names = new(StringComparer.OrdinalIgnoreCase);
  private readonly Dictionary<string, Session> _tickets = new(StringComparer.Ordinal);

  /// <summary>Starts a session, ending the one that the name had, and returns its ticket.</summary>
  public string Open(string name) {
    Close(name);
    var session = new Session(name, Convert.ToBase64String(RandomNumberGenerator.GetBytes(TICKET_SIZE)));
    _names.Add(name, session);
    _tickets.Add(session.Ticket, session);
    return session.Ticket;
  }

  /// <summary>Takes a ticket back. Its session counts as connected again.</summary>
  /// <returns>The name of its owner, or null when the ticket is worth nothing.</returns>
  public string? Resume(string ticket, TimeSpan now) {
    if (!_tickets.TryGetValue(ticket, out var session)) { return null; }

    if (now - session.DroppedAt >= Grace) {
      Close(session.Name);
      return null;
    }

    session.DroppedAt = null;
    return session.Name;
  }

  /// <summary>Starts to count how long the ticket of a name still lasts.</summary>
  public void Disconnect(string name, TimeSpan now) {
    if (_names.TryGetValue(name, out var session)) { session.DroppedAt = now; }
  }

  /// <summary>Ends the session of a name.</summary>
  /// <returns>False when it has none.</returns>
  public bool Close(string name) {
    if (!_names.Remove(name, out var session)) { return false; }

    _tickets.Remove(session.Ticket);
    return true;
  }

  private sealed class Session(string name, string ticket) {
    public string Name { get; } = name;
    public string Ticket { get; } = ticket;
    public TimeSpan? DroppedAt { get; set; }
  }
}
