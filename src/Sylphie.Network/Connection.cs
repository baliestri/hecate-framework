// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Buffers.Binary;
using System.Net.Sockets;
using System.Threading.Channels;

namespace Sylphie.Network;

/// <summary>TCP connection to one peer. Its public members never block.</summary>
public sealed class Connection {
  private const int HEADER_SIZE = sizeof(ushort);
  private readonly MessageCatalog _catalog;
  private readonly NetworkOptions _options;
  private readonly Channel<byte[]> _outgoing;
  private readonly Socket _socket;
  private volatile bool _isFinishing;
  private int _reason;

  internal Connection(int id, Socket socket, MessageCatalog catalog, NetworkOptions options) {
    Id = id;
    _socket = socket;
    _socket.NoDelay = true;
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

    var sized = new byte[HEADER_SIZE + frame.Length];
    BinaryPrimitives.WriteUInt16LittleEndian(sized, checked((ushort)frame.Length));
    frame.CopyTo(sized, HEADER_SIZE);
    if (!_outgoing.Writer.TryWrite(sized) &&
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
    _socket.Dispose();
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
    }
  }

  private async Task<DisconnectReason> ReceiveAsync(ChannelWriter<NetworkEvent> events, CancellationToken stop) {
    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stop);
    try {
      var stream = new NetworkStream(_socket, false);
      await using var _ = stream.ConfigureAwait(false);
      var header = new byte[HEADER_SIZE];
      while (true) {
        // A finishing connection keeps its last deadline, so the peer cannot hold it open.
        if (!_isFinishing) { timeout.CancelAfter(_options.IdleTimeout); }

        await stream.ReadExactlyAsync(header, timeout.Token).ConfigureAwait(false);
        var size = BinaryPrimitives.ReadUInt16LittleEndian(header);
        if (size == 0 ||
            size > _options.MaximumFrame) { return DisconnectReason.InvalidData; }

        var frame = new byte[size];
        await stream.ReadExactlyAsync(frame, timeout.Token).ConfigureAwait(false);
        var message = _catalog.Decode(frame);
        if (_isFinishing) { continue; }

        await events.WriteAsync(new NetworkEvent(NetworkEventKind.Message, this, message), stop).ConfigureAwait(false);
      }
    }
    catch (ProtocolException) { return DisconnectReason.InvalidData; }
    catch (OperationCanceledException) when (!stop.IsCancellationRequested) { return DisconnectReason.TimedOut; }
    catch (Exception error) when (error is IOException or SocketException or ObjectDisposedException) {
      return DisconnectReason.Closed;
    }
  }

  private async Task SendQueuedAsync(CancellationToken stop) {
    try {
      await foreach (var frame in _outgoing.Reader.ReadAllAsync(stop).ConfigureAwait(false))
        for (var sent = 0; sent < frame.Length;)
          sent += await _socket.SendAsync(frame.AsMemory(sent), stop).ConfigureAwait(false);

      // The peer reads everything, sees the end and closes its side, which ends the receiving loop here.
      _socket.Shutdown(SocketShutdown.Send);
    }
    catch (Exception error) when (error is OperationCanceledException or SocketException or ObjectDisposedException) {
      Close();
    }
  }
}
