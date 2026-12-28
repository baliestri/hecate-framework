// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Net.WebSockets;

namespace Sylphie.Tests.Network;

/// <summary>Never receives anything and, once aborted, throws what the one of a client does.</summary>
internal sealed class FragileSocket : WebSocket {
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
    => ThrowOnceAbortedAsync();

  public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription,
    CancellationToken token)
    => ThrowOnceAbortedAsync();

  public override async Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken token) {
    await ThrowOnceAbortedAsync().ConfigureAwait(false);
    return new WebSocketReceiveResult(0, WebSocketMessageType.Close, true);
  }

  public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage,
    CancellationToken token)
    => ThrowOnceAbortedAsync();

  private async Task ThrowOnceAbortedAsync() {
    await _aborted.Task.ConfigureAwait(false);
    throw new InvalidOperationException("The WebSocket is not connected.");
  }
}
