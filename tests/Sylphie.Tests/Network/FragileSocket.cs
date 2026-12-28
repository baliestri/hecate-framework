// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Net.WebSockets;

namespace Sylphie.Tests.Network;

/// <summary>Never finishes sending and, once aborted, throws what the one of a client does.</summary>
/// <param name="incoming">Message that arrives again and again, or null when nothing arrives.</param>
internal sealed class FragileSocket(byte[]? incoming = null) : WebSocket {
  private readonly TaskCompletionSource _aborted = new(TaskCreationOptions.RunContinuationsAsynchronously);

  public override WebSocketCloseStatus? CloseStatus => null;
  public override string? CloseStatusDescription => null;
  public override WebSocketState State => WebSocketState.Open;
  public override string? SubProtocol => null;

  public override void Abort()
    => _aborted.TrySetResult();

  public override void Dispose()
    => Abort();

  public override Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken token)
    => ThrowOnceAbortedAsync(token);

  public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription,
    CancellationToken token)
    => ThrowOnceAbortedAsync(token);

  public override async Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken token) {
    if (incoming is null ||
        _aborted.Task.IsCompleted) { await ThrowOnceAbortedAsync(token).ConfigureAwait(false); }

    incoming.CopyTo(buffer.AsSpan());
    return new WebSocketReceiveResult(incoming!.Length, WebSocketMessageType.Binary, true);
  }

  public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage,
    CancellationToken token)
    => ThrowOnceAbortedAsync(token);

  private async Task ThrowOnceAbortedAsync(CancellationToken token) {
    await _aborted.Task.WaitAsync(token).ConfigureAwait(false);
    throw new InvalidOperationException("The WebSocket is not connected.");
  }
}
