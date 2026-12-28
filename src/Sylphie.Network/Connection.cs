// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Net.WebSockets;
using System.Threading.Channels;

namespace Sylphie.Network;

/// <summary>Connection to one peer, over a WebSocket. Its public members never block.</summary>
public sealed class Connection {
  private readonly MessageCatalog _catalog;
  private readonly NetworkOptions _options;
  private readonly Channel<byte[]> _outgoing;
  private readonly WebSocket _socket;
  private volatile bool _isFinishing;
  private int _reason;

  internal Connection(int id, WebSocket socket, MessageCatalog catalog, NetworkOptions options) {
    Id = id;
    _socket = socket;
    _catalog = catalog;
    _options = options;
    _outgoing = Channel.CreateBounded<byte[]>(options.OutgoingLimit);
  }

  /// <summary>Unique among the connections of the same server or client.</summary>
  public int Id { get; }

  /// <summary>Why the connection ended, or None while it is open.</summary>
  public DisconnectReason Reason => (DisconnectReason)Volatile.Read(ref _reason);

  /// <summary>Queues a message. Does nothing when the connection already ended.</summary>
  /// <exception cref="ArgumentException">
  ///   The message is not registered, or is larger than <see cref="NetworkOptions.MaximumFrame" />.
  /// </exception>
  public void Send(IMessage message) {
    var frame = _catalog.Encode(message);
    if (frame.Length > _options.MaximumFrame) {
      throw new ArgumentException(
        $"{message.GetType().Name} has {frame.Length} bytes, and the limit is {_options.MaximumFrame}.",
        nameof(message));
    }

    if (!_outgoing.Writer.TryWrite(frame) &&
        !_isFinishing) { Close(DisconnectReason.SlowPeer); }
  }

  /// <summary>Closes after sending what is queued. Messages that arrive from now on are ignored.</summary>
  public void Finish() {
    _isFinishing = true;
    _outgoing.Writer.TryComplete();
  }

  /// <summary>Closes right now. Only the first reason is kept.</summary>
  public void Close(DisconnectReason reason = DisconnectReason.Closed) {
    Interlocked.CompareExchange(ref _reason, (int)reason, (int)DisconnectReason.None);
    _isFinishing = true;
    _outgoing.Writer.TryComplete();
    _socket.Abort();
  }

  /// <summary>Exchanges messages until the connection ends or the owner stops.</summary>
  internal async Task RunAsync(ChannelWriter<NetworkEvent> events, CancellationToken stop) {
    var sending = Task.CompletedTask;
    try {
      await events.WriteAsync(new NetworkEvent(NetworkEventKind.Connected, this), stop).ConfigureAwait(false);
      sending = SendQueuedAsync(stop);
      Close(await ReceiveAsync(events, stop).ConfigureAwait(false));
      await events.WriteAsync(new NetworkEvent(NetworkEventKind.Disconnected, this), stop).ConfigureAwait(false);
    }
    catch (OperationCanceledException) when (stop.IsCancellationRequested) {
      // The owner no longer reads events.
    }
    finally {
      Close();
      await sending.ConfigureAwait(false);
      _socket.Dispose();
    }
  }

  private async Task<DisconnectReason> ReceiveAsync(ChannelWriter<NetworkEvent> events, CancellationToken stop) {
    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stop);
    try {
      // One more byte than the limit shows that a message is larger, whether or not it has ended.
      var buffer = new byte[_options.MaximumFrame + 1];
      while (true) {
        // A finishing connection keeps its last deadline, so the peer cannot hold it open.
        if (!_isFinishing) { timeout.CancelAfter(_options.IdleTimeout); }

        var size = 0;
        for (var isComplete = false; !isComplete;) {
          var part = await _socket.ReceiveAsync(buffer.AsMemory(size), timeout.Token).ConfigureAwait(false);
          if (part.MessageType == WebSocketMessageType.Close) { return DisconnectReason.Closed; }

          size += part.Count;
          if (part.MessageType != WebSocketMessageType.Binary ||
              size > _options.MaximumFrame) { return DisconnectReason.InvalidData; }

          isComplete = part.EndOfMessage;
        }

        var message = _catalog.Decode(buffer.AsSpan(0, size));
        if (_isFinishing) { continue; }

        await events.WriteAsync(new NetworkEvent(NetworkEventKind.Message, this, message), stop).ConfigureAwait(false);
      }
    }
    catch (ProtocolException) { return DisconnectReason.InvalidData; }
    catch (OperationCanceledException) when (!stop.IsCancellationRequested) { return DisconnectReason.TimedOut; }
    // Once the connection ended here, what the socket throws depends on what it was doing.
    catch (Exception error) when (error is WebSocketException || Reason != DisconnectReason.None) {
      return DisconnectReason.Closed;
    }
  }

  private async Task SendQueuedAsync(CancellationToken stop) {
    try {
      await foreach (var frame in _outgoing.Reader.ReadAllAsync(stop).ConfigureAwait(false))
        await _socket.SendAsync(frame.AsMemory(), WebSocketMessageType.Binary, true, stop).ConfigureAwait(false);

      // The peer reads everything, sees the end and closes its side, which ends the receiving loop here.
      await _socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, stop).ConfigureAwait(false);
    }
    catch (Exception error) when
      (error is OperationCanceledException or WebSocketException or InvalidOperationException) {
      Close();
    }
  }
}
