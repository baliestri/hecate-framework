// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Buffers.Binary;
using System.Net.WebSockets;
using System.Threading.Channels;

namespace Sylphie.Network;

/// <summary>Connection to one peer, over a WebSocket. Its public members never block.</summary>
public sealed class Connection {
  /// <summary>The type, and when the client sent it, which only the client understands.</summary>
  private const int PING_SIZE = 1 + sizeof(long);

  private readonly MessageCatalog _catalog;
  private readonly bool _isClient;
  private readonly NetworkOptions _options;
  private readonly Channel<byte[]> _outgoing;
  private readonly WebSocket _socket;
  private readonly long _start;
  private volatile bool _isFinishing;
  private long _latency = -1;
  private int _reason;

  internal Connection(int id, WebSocket socket, MessageCatalog catalog, NetworkOptions options, bool isClient) {
    Id = id;
    _socket = socket;
    _catalog = catalog;
    _options = options;
    _isClient = isClient;
    _start = options.Time.GetTimestamp();
    _outgoing = Channel.CreateBounded<byte[]>(options.OutgoingLimit);
  }

  /// <summary>Unique among the connections of the same server or client.</summary>
  public int Id { get; }

  /// <summary>Why the connection ended, or None while it is open.</summary>
  public DisconnectReason Reason => (DisconnectReason)Volatile.Read(ref _reason);

  /// <summary>Time that the last ping took to go and come back, or null without one or after the end.</summary>
  internal TimeSpan? Latency
    => Reason == DisconnectReason.None && Volatile.Read(ref _latency) is >= 0 and var ticks
      ? TimeSpan.FromTicks(ticks)
      : null;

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

    Enqueue(frame);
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
      var pings = StartPings();
      await using (pings.ConfigureAwait(false)) { Close(await ReceiveAsync(events, stop).ConfigureAwait(false)); }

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

  private void Enqueue(byte[] frame) {
    if (!_outgoing.Writer.TryWrite(frame) &&
        !_isFinishing) { Close(DisconnectReason.SlowPeer); }
  }

  /// <summary>Sends a ping now and then, until the result is disposed. In a server, it never does.</summary>
  private ITimer StartPings() {
    var isOn = _isClient && _options.PingInterval != Timeout.InfiniteTimeSpan;
    return _options.Time.CreateTimer(_ => Ping(), null, isOn ? TimeSpan.Zero : Timeout.InfiniteTimeSpan,
      _options.PingInterval);
  }

  private void Ping() {
    var frame = new byte[PING_SIZE];
    frame[0] = MessageCatalog.PING;
    BinaryPrimitives.WriteInt64LittleEndian(frame.AsSpan(1), _options.Time.GetTimestamp());
    Enqueue(frame);
  }

  /// <summary>Answers a ping in a server, and reads the answer to one in a client.</summary>
  private void HandlePing(ReadOnlySpan<byte> frame) {
    if (frame.Length != PING_SIZE) {
      throw new ProtocolException($"A ping has {PING_SIZE} bytes, not {frame.Length}.");
    }

    if (!_isClient) {
      Enqueue(frame.ToArray());
      return;
    }

    var (sent, now) = (BinaryPrimitives.ReadInt64LittleEndian(frame[1..]), _options.Time.GetTimestamp());
    if (sent < _start ||
        sent > now) { throw new ProtocolException("The answer is to a ping that was never sent."); }

    Volatile.Write(ref _latency, _options.Time.GetElapsedTime(sent, now).Ticks);
  }

  private async Task<DisconnectReason> ReceiveAsync(ChannelWriter<NetworkEvent> events, CancellationToken stop) {
    // The deadline keeps its reason before it aborts the socket. A token given to the socket would abort it first, and
    // who found it like that, sending or receiving, would say that the connection was closed.
    using var timeout = new CancellationTokenSource(Timeout.InfiniteTimeSpan, _options.Time);
    await using var expiry = timeout.Token.Register(() => Close(DisconnectReason.TimedOut)).ConfigureAwait(false);
    try {
      // One more byte than the limit shows that a message is larger, whether or not it has ended.
      var buffer = new byte[_options.MaximumFrame + 1];
      // Who only pings a server never said who it is, and does not keep its place.
      var isKnown = _isClient;
      timeout.CancelAfter(_options.IdleTimeout);
      while (true) {
        var size = 0;
        for (var isComplete = false; !isComplete;) {
          var part = await _socket.ReceiveAsync(buffer.AsMemory(size), stop).ConfigureAwait(false);
          if (part.MessageType == WebSocketMessageType.Close) { return DisconnectReason.Closed; }

          size += part.Count;
          if (part.MessageType != WebSocketMessageType.Binary ||
              size > _options.MaximumFrame) { return DisconnectReason.InvalidData; }

          isComplete = part.EndOfMessage;
        }

        if (size > 0 &&
            buffer[0] == MessageCatalog.PING) { HandlePing(buffer.AsSpan(0, size)); }
        else {
          var message = _catalog.Decode(buffer.AsSpan(0, size));
          if (_isFinishing) { continue; }

          isKnown = true;
          await events.WriteAsync(new NetworkEvent(NetworkEventKind.Message, this, message), stop)
            .ConfigureAwait(false);
        }

        // A finishing connection keeps its last deadline, so the peer cannot hold it open.
        if (isKnown && !_isFinishing) { timeout.CancelAfter(_options.IdleTimeout); }
      }
    }
    catch (ProtocolException) { return DisconnectReason.InvalidData; }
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
