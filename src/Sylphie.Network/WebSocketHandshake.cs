// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;

namespace Sylphie.Network;

/// <summary>Server side of the HTTP request that opens a WebSocket, as RFC 6455 describes it.</summary>
internal static class WebSocketHandshake {
  private const int MAXIMUM_REQUEST = 8 * 1024;
  private const int KEY_SIZE = 16;
  private const string END = "\r\n\r\n";

  /// <summary>Joined to the key of the client, proves that the answer came from who understands the protocol.</summary>
  private const string ACCEPT_SUFFIX = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";

  /// <summary>Reads the request and answers it. Returns null when it did not open a WebSocket.</summary>
  /// <param name="socket">Connection that was just accepted. It is closed when the result is null.</param>
  /// <param name="isFull">Whether there is no place for another connection.</param>
  /// <param name="deadline">Ends the wait for who is slow.</param>
  internal static async Task<WebSocket?> AcceptAsync(Socket socket, bool isFull, CancellationToken deadline) {
    var stream = new NetworkStream(socket, true);
    var isOpen = false;
    try {
      // Small messages leave at once.
      socket.NoDelay = true;
      if (await ReadAsync(stream, deadline).ConfigureAwait(false) is not { } request) { return null; }

      var status = Check(request, out var key);
      if (status == 101 && isFull) { status = 503; }

      await stream.WriteAsync(Encoding.ASCII.GetBytes(Answer(status, key)), deadline).ConfigureAwait(false);
      if (status == 101) {
        isOpen = true;
        return WebSocket.CreateFromStream(stream, new WebSocketCreationOptions { IsServer = true });
      }

      // Closing with something still to read could erase the answer before the other side sees it.
      socket.Shutdown(SocketShutdown.Send);
      var rest = new byte[1024];
      while (await stream.ReadAsync(rest, deadline).ConfigureAwait(false) > 0) { }

      return null;
    }
    catch (Exception error) when (error is IOException or SocketException or OperationCanceledException) {
      return null;
    }
    finally {
      if (!isOpen) { await stream.DisposeAsync().ConfigureAwait(false); }
    }
  }

  /// <summary>Reads up to the end of the request, or to where it is already clear that it is not one.</summary>
  /// <returns>Null when the other side gave up.</returns>
  private static async Task<string?> ReadAsync(NetworkStream stream, CancellationToken deadline) {
    var buffer = new byte[MAXIMUM_REQUEST];
    for (var size = 0; size < buffer.Length;) {
      var count = await stream.ReadAsync(buffer.AsMemory(size), deadline).ConfigureAwait(false);
      if (count == 0) { return null; }

      size += count;
      // A request starts with the name of its method. TLS, for example, does not, and would never end.
      if (!char.IsAsciiLetterUpper((char)buffer[0]) ||
          buffer.AsSpan(0, size).IndexOf("\r\n\r\n"u8) >= 0) { return Encoding.Latin1.GetString(buffer, 0, size); }
    }

    return "";
  }

  /// <summary>Returns the status that a request deserves, and its key when the status is 101.</summary>
  private static int Check(string request, out string key) {
    key = "";
    // A client waits for the answer before sending anything else.
    if (!request.EndsWith(END, StringComparison.Ordinal)) { return 400; }

    var lines = request[..^END.Length].Split("\r\n");
    if (lines[0].Split(' ') is not [var method, { Length: > 0 }, "HTTP/1.1" or "HTTP/1.0"] start) { return 400; }

    var headers = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
    foreach (var line in lines.AsSpan(1)) {
      var colon = line.IndexOf(':', StringComparison.Ordinal);
      if (colon <= 0 ||
          line.AsSpan(0, colon).ContainsAny(" \t")) { return 400; }

      var name = line[..colon];
      if (!headers.TryGetValue(name, out var values)) { headers.Add(name, values = []); }

      values.Add(line[(colon + 1)..].Trim());
    }

    if (!Lists(headers, "Connection", "Upgrade") ||
        !Lists(headers, "Upgrade", "websocket") ||
        !Lists(headers, "Sec-WebSocket-Version", "13")) { return 426; }

    if (!string.Equals(method, "GET", StringComparison.Ordinal) ||
        !string.Equals(start[2], "HTTP/1.1", StringComparison.Ordinal) ||
        !headers.TryGetValue("Sec-WebSocket-Key", out var keys) ||
        keys is not [var only] ||
        !IsKey(only)) { return 400; }

    key = only;
    return 101;
  }

  /// <summary>Tells whether a header has a value, alone or among others.</summary>
  private static bool Lists(Dictionary<string, List<string>> headers, string name, string value)
    => headers.TryGetValue(name, out var lines) &&
       lines.Exists(line
         => line.Split(',', StringSplitOptions.TrimEntries).Contains(value, StringComparer.OrdinalIgnoreCase));

  private static bool IsKey(string text) {
    Span<byte> key = stackalloc byte[KEY_SIZE + 2];
    return Convert.TryFromBase64String(text, key, out var size) && size == KEY_SIZE;
  }

  private static string Answer(int status, string key)
    => status switch {
      101 => "HTTP/1.1 101 Switching Protocols\r\nConnection: Upgrade\r\nUpgrade: websocket\r\n" +
             $"Sec-WebSocket-Accept: {Accept(key)}{END}",
      426 => "HTTP/1.1 426 Upgrade Required\r\nConnection: Upgrade, close\r\nUpgrade: websocket\r\n" +
             $"Sec-WebSocket-Version: 13\r\nContent-Length: 0{END}",
      503 => $"HTTP/1.1 503 Service Unavailable\r\nConnection: close\r\nContent-Length: 0{END}",
      var _ => $"HTTP/1.1 400 Bad Request\r\nConnection: close\r\nContent-Length: 0{END}"
    };

  // The protocol asks for SHA-1, which protects nothing here.
  private static string Accept(string key)
    => Convert.ToBase64String(SHA1.HashData(Encoding.ASCII.GetBytes(key + ACCEPT_SUFFIX)));
}
