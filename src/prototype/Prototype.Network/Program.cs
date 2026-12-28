// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Prototype.Network;
using Sylphie.Network;

try {
  var options = ShowcaseOptions.Parse(args);
  return options.Mode switch {
    Mode.Server => RunServer(options),
    Mode.Client => RunClient(options),
    var _ => new Tour(Console.WriteLine, TimeSpan.FromSeconds(10)).Run() ? 0 : 1
  };
}
catch (Exception error) when (error is FormatException or SocketException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}

static int RunServer(ShowcaseOptions options) {
  using var server = new CounterServer(new IPEndPoint(IPAddress.Parse(options.Address), options.Port),
    new NetworkOptions(), Console.WriteLine);
  Console.WriteLine($"Listening on {server.EndPoint}. {ServerCommands.HELP}");
  RunLoop(server.Update, new ServerCommands(server, Console.WriteLine).Run);
  return 0;
}

static int RunClient(ShowcaseOptions options) {
  var server = new UriBuilder(Uri.UriSchemeWs, options.Address, options.Port).Uri;
  using var client = new CounterClient(server, new NetworkOptions(), Console.WriteLine) {
    Version = options.Version
  };
  Console.WriteLine($"Connecting to {server}. {ClientCommands.Help}");
  RunLoop(client.Update, new ClientCommands(client, Console.WriteLine).Run, client);
  return client.Refusal is null ? 0 : 1;
}

static void RunLoop(Action<double> update, Func<string, bool> run, CounterClient? client = null) {
  var input = new ConsoleInput();
  var previous = Stopwatch.GetTimestamp();
  // A refused client has nothing else to do.
  while (client?.Refusal is null) {
    while (input.TryRead(out var line))
      if (!run(line)) { return; }

    var now = Stopwatch.GetTimestamp();
    update(Stopwatch.GetElapsedTime(previous, now).TotalSeconds);
    previous = now;
    Thread.Sleep(5);
  }
}
