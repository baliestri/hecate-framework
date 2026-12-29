// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Net;
using System.Net.Sockets;

namespace Sylphie.Network;

/// <summary>Connects to the address of a name that answers first.</summary>
internal static class AddressRace {
  /// <summary>How long an address has to answer before the next one is also tried.</summary>
  private readonly static TimeSpan _headStart = TimeSpan.FromMilliseconds(250);

  /// <summary>Finds the addresses of a name and connects to one of them.</summary>
  /// <exception cref="SocketException">The name does not exist, or none of its addresses accepted.</exception>
  internal static async Task<Socket> ConnectAsync(DnsEndPoint server, CancellationToken token) {
    var addresses = await Dns.GetHostAddressesAsync(server.Host, token).ConfigureAwait(false);
    return await RunAsync(addresses, (address, stop) => ConnectAsync(new IPEndPoint(address, server.Port), stop),
      _headStart, token).ConfigureAwait(false);
  }

  /// <summary>
  ///   Tries one address after the other without giving up on the previous ones, since one that never answers, such as an
  ///   IPv6 address in a network without it, would take all the time that there is.
  /// </summary>
  internal static async Task<Socket> RunAsync(IPAddress[] addresses,
    Func<IPAddress, CancellationToken, Task<Socket>> connect, TimeSpan headStart, CancellationToken token) {
    using var stop = CancellationTokenSource.CreateLinkedTokenSource(token);
    var attempts = new List<Task<Socket>>();
    var error = new SocketException((int)SocketError.HostNotFound);
    try {
      for (var next = 0; next < addresses.Length || attempts.Count > 0;) {
        if (next < addresses.Length) { attempts.Add(connect(addresses[next++], stop.Token)); }

        var turn = Task.Delay(next < addresses.Length ? headStart : Timeout.InfiniteTimeSpan, stop.Token);
        var finished = await Task.WhenAny([.. attempts, turn]).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        if (finished is not Task<Socket> attempt) { continue; }

        attempts.Remove(attempt);
        try { return await attempt.ConfigureAwait(false); }
        catch (SocketException refusal) { error = refusal; }
      }

      throw error;
    }
    finally {
      await stop.CancelAsync().ConfigureAwait(false);
      foreach (var attempt in attempts) await AbandonAsync(attempt).ConfigureAwait(false);
    }
  }

  private static async Task<Socket> ConnectAsync(IPEndPoint address, CancellationToken token) {
    // Small messages leave at once.
    var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
    try {
      await socket.ConnectAsync(address, token).ConfigureAwait(false);
      return socket;
    }
    catch {
      socket.Dispose();
      throw;
    }
  }

  /// <summary>Closes the connection of an attempt that lost, in case it still got one.</summary>
  private static async Task AbandonAsync(Task<Socket> attempt) {
    try { (await attempt.ConfigureAwait(false)).Dispose(); }
    catch (Exception error) when (error is SocketException or OperationCanceledException) {
      // It lost.
    }
  }
}
