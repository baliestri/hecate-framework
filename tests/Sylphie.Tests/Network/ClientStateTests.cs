// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Sylphie.Network;

namespace Sylphie.Tests.Network;

public sealed class ClientStateTests {
  private readonly static MessageCatalog _catalog = new MessageCatalog().Register<Note>(7);
  private readonly static IPEndPoint _anyPort = new(IPAddress.Loopback, 0);

  private readonly static NetworkOptions _options = new() { RetryDelay = TimeSpan.FromMilliseconds(20) };

  // An attempt ends only by its own outcome, and the next one does not come before the end of the test. With little CPU,
  // starting the encryption takes longer than the default of ConnectTimeout, which would then be the failure.
  private readonly static NetworkOptions _patient = new() {
    ConnectTimeout = TimeSpan.FromHours(1), RetryDelay = TimeSpan.FromHours(1)
  };

  // Only ends a test that would never end by itself.
  private readonly static TimeSpan _patience = TimeSpan.FromMinutes(2);

  [Fact]
  public async Task FollowsTheConnection() {
    using var server = new NetworkServer(_anyPort, _catalog, _options);
    using var client = new NetworkClient(new Uri($"ws://{server.EndPoint}"), _catalog, _patient);
    var connection = await ReadAsync(client, NetworkEventKind.Connected);
    Assert.Equal((ClientState.Connected, ConnectionFailure.None), (client.State, client.LastFailure));
    var accepted = await ReadAsync(server);
    accepted.Close();
    await ReadAsync(client, NetworkEventKind.Disconnected);
    // Losing a connection is not failing to open one.
    Assert.Equal((ClientState.Waiting, ConnectionFailure.None), (client.State, client.LastFailure));
    Assert.Equal(DisconnectReason.Closed, connection.Reason);
  }

  [Fact]
  public async Task IsConnectingUntilSomeoneAnswers() {
    // With the time of the computer, a pause of this process could end the attempt before the test looks at it.
    var time = new ManualTime();
    var options = _options with { Time = time };
    using var mute = Listen();
    using var client = new NetworkClient(new Uri($"ws://{mute.LocalEndpoint}"), _catalog, options);
    using var accepted = await mute.AcceptSocketAsync(TestContext.Current.CancellationToken);
    Assert.Equal(1, time.CountDueIn(options.ConnectTimeout));
    time.Advance(options.ConnectTimeout - TimeSpan.FromTicks(1));
    Assert.Equal((ClientState.Connecting, ConnectionFailure.None), (client.State, client.LastFailure));
    time.Advance(TimeSpan.FromTicks(1));
    await UntilAsync(() => client.State == ClientState.Waiting);
    Assert.Equal(ConnectionFailure.Unreachable, client.LastFailure);
  }

  [Fact]
  public async Task IsConnectingAgainInTheNextAttempt() {
    var time = new ManualTime();
    var options = _options with { Time = time };
    using var mute = Listen();
    using var client = new NetworkClient(new Uri($"ws://{mute.LocalEndpoint}"), _catalog, options);
    using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
    limit.CancelAfter(_patience);
    using var first = await mute.AcceptSocketAsync(limit.Token);
    // Without a request, the connection would not end with the attempt, and the next one would use it.
    Assert.NotEqual(0, await first.ReceiveAsync(new byte[4096], limit.Token));
    Assert.Equal(1, time.CountDueIn(options.ConnectTimeout));
    time.Advance(options.ConnectTimeout);
    await UntilAsync(() => time.CountDueIn(options.RetryDelay) == 1);
    Assert.Equal((ClientState.Waiting, ConnectionFailure.Unreachable), (client.State, client.LastFailure));
    time.Advance(options.RetryDelay);
    using var second = await mute.AcceptSocketAsync(limit.Token);
    // What is known of the previous attempt stays until this one ends.
    Assert.Equal((ClientState.Connecting, ConnectionFailure.Unreachable), (client.State, client.LastFailure));
  }

  [Fact]
  [SuppressMessage("ReSharper", "DisposeOnUsingVariable",
    Justification = "Windows needs the port to be free before the server takes it.")]
  public async Task NobodyListensUntilSomeoneDoes() {
    // Has the port and does not listen. Linux lets the server share it; Windows does not, so the port is let go there.
    using var port = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
    port.Bind(_anyPort);
    var endPoint = (IPEndPoint)port.LocalEndPoint!;
    if (!OperatingSystem.IsLinux()) { port.Dispose(); }

    using var client = new NetworkClient(new Uri($"ws://{endPoint}"), _catalog, _options);
    await UntilAsync(() => client.LastFailure == ConnectionFailure.Unreachable);
    Assert.False(client.TryRead(out var _));
    using var server = new NetworkServer(endPoint, _catalog, _options);
    await ReadAsync(client, NetworkEventKind.Connected);
    Assert.Equal((ClientState.Connected, ConnectionFailure.None), (client.State, client.LastFailure));
  }

  [Fact]
  public async Task AFullServerRefusesUntilThereIsAPlace() {
    using var server = new NetworkServer(_anyPort, _catalog, _options with { MaximumConnections = 1 });
    var address = new Uri($"ws://{server.EndPoint}");
    using var first = new NetworkClient(address, _catalog, _patient);
    var connection = await ReadAsync(first, NetworkEventKind.Connected);
    using var second = new NetworkClient(address, _catalog, _options);
    await UntilAsync(() => second.LastFailure == ConnectionFailure.Refused);
    Assert.False(second.TryRead(out var _));
    connection.Close();
    await ReadAsync(second, NetworkEventKind.Connected);
    Assert.Equal((ClientState.Connected, ConnectionFailure.None), (second.State, second.LastFailure));
  }

  [Theory]
  [InlineData("HTTP/1.1 502 Bad Gateway\r\nContent-Length: 0\r\n\r\n")]
  [InlineData("HTTP/1.1 200 OK\r\nContent-Length: 0\r\n\r\n")]
  [InlineData("Welcome!\r\n\r\n")]
  [InlineData("")]
  public async Task SomethingElseThatAnswersRefuses(string answer) {
    using var other = Listen();
    using var client = new NetworkClient(new Uri($"ws://{other.LocalEndpoint}"), _catalog, _patient);
    using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
    limit.CancelAfter(_patience);
    // One attempt asks again when who is there hangs up without a word.
    while (client.State == ClientState.Connecting) {
      if (!other.Pending()) {
        await Task.Delay(1, limit.Token);
        continue;
      }

      using var accepted = await other.AcceptSocketAsync(limit.Token);
      await accepted.ReceiveAsync(new byte[4096], limit.Token);
      await accepted.SendAsync(Encoding.ASCII.GetBytes(answer), limit.Token);
    }

    Assert.Equal((ClientState.Waiting, ConnectionFailure.Refused), (client.State, client.LastFailure));
  }

  [Fact]
  public async Task ACertificateThatNobodyTrustsIsNotAccepted() {
    using var other = Listen();
    var address = new Uri($"wss://localhost:{((IPEndPoint)other.LocalEndpoint).Port}");
    using var client = new NetworkClient(address, _catalog, _patient);
    using var accepted = await other.AcceptSocketAsync(TestContext.Current.CancellationToken);
    using var key = RSA.Create(2048);
    var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    using var created =
      request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
    // Windows cannot serve with a key that is only in memory, as a new one is.
    using var certificate = X509CertificateLoader.LoadPkcs12(created.Export(X509ContentType.Pkcs12), null);
    await using var tls = new SslStream(new NetworkStream(accepted, false));
    // With TLS 1.3, only the client knows by the end of this that it did not work.
    _ = await Record.ExceptionAsync(() => tls.AuthenticateAsServerAsync(certificate));
    await UntilAsync(() => client.State == ClientState.Waiting);
    Assert.Equal(ConnectionFailure.Untrusted, client.LastFailure);
  }

  [Fact]
  public async Task AServerWithoutEncryptionIsNotTrustedWithIt() {
    using var server = new NetworkServer(_anyPort, _catalog, _options);
    using var client = new NetworkClient(new Uri($"wss://{server.EndPoint}"), _catalog, _patient);
    await UntilAsync(() => client.State == ClientState.Waiting);
    Assert.Equal(ConnectionFailure.Untrusted, client.LastFailure);
  }

  [Fact]
  public void ANameThatDoesNotExistIsUnreachable() {
    // Asking for a real one would leave this computer.
    var error = new WebSocketException("", new HttpRequestException(HttpRequestError.NameResolutionError));
    Assert.Equal(ConnectionFailure.Unreachable, NetworkClient.Classify(error));
  }

  [Fact]
  public async Task NothingIsOpenAfterDispose() {
    using var server = new NetworkServer(_anyPort, _catalog, _options);
    var client = new NetworkClient(new Uri($"ws://{server.EndPoint}"), _catalog, _options);
    await ReadAsync(client, NetworkEventKind.Connected);
    client.Dispose();
    Assert.Equal(ClientState.Waiting, client.State);
  }

  private static TcpListener Listen() {
    var listener = new TcpListener(_anyPort);
    listener.Start();
    return listener;
  }

  private static async Task<Connection> ReadAsync(NetworkServer server) {
    NetworkEvent item = default;
    await UntilAsync(() => server.TryRead(out item)).ConfigureAwait(false);
    return item.Connection;
  }

  /// <summary>Reads the next event, which must be of the given kind.</summary>
  private static async Task<Connection> ReadAsync(NetworkClient client, NetworkEventKind kind) {
    NetworkEvent item = default;
    await UntilAsync(() => client.TryRead(out item)).ConfigureAwait(false);
    Assert.Equal(kind, item.Kind);
    return item.Connection;
  }

  private static async Task UntilAsync(Func<bool> condition) {
    using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
    limit.CancelAfter(_patience);
    while (!condition()) await Task.Delay(1, limit.Token).ConfigureAwait(false);
  }
}
