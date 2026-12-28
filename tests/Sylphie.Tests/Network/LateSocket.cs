// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Net.WebSockets;

namespace Sylphie.Tests.Network;

/// <summary>
///   Delivers a message only after being aborted, as when that happens while it is being read. From then on, whatever
///   else is asked of it fails.
/// </summary>
/// <param name="incoming">The message that arrives.</param>
internal sealed class LateSocket(byte[] incoming) : WebSocket {
  private readonly TaskCompletionSource _aborted = new(TaskCreationOptions.RunContinuationsAsynchronously);

  public override WebSocketCloseStatus? CloseStatus => null;
  public override string? CloseStatusDescription => null;
  public override WebSocketState State => _aborted.Task.IsCompleted ? WebSocketState.Aborted : WebSocketState.Open;
  public override string? SubProtocol => null;

  public override void Abort()
    => _aborted.TrySetResult();

  public override void Dispose()
    => Abort();

  public override Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken token)
    => FailOnceAbortedAsync();

  public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription,
    CancellationToken token)
    => FailOnceAbortedAsync();

  public override async Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken token) {
    if (_aborted.Task.IsCompleted) { await FailOnceAbortedAsync().ConfigureAwait(false); }

    // Who receives with a token that is canceled aborts the socket, as the real one does.
    await using var registration = token.Register(Abort).ConfigureAwait(false);
    await _aborted.Task.ConfigureAwait(false);
    incoming.CopyTo(buffer.AsSpan());
    return new WebSocketReceiveResult(incoming.Length, WebSocketMessageType.Binary, true);
  }

  public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage,
    CancellationToken token)
    => FailOnceAbortedAsync();

  private async Task FailOnceAbortedAsync() {
    await _aborted.Task.ConfigureAwait(false);
    throw new WebSocketException(WebSocketError.InvalidState);
  }
}
