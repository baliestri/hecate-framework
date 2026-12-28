// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Prototype.Authentication;
using Sylphie.Network;

try {
  var options = ShowcaseOptions.Parse(args);
  return options.Mode switch {
    Mode.Server => RunServer(options),
    Mode.Client => RunClient(options),
    var _ => new Tour(Console.WriteLine, TimeSpan.FromSeconds(10)).Run() ? 0 : 1
  };
}
catch (Exception error) when
  (error is FormatException or SocketException or InvalidDataException or IOException or UnauthorizedAccessException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}

static int RunServer(ShowcaseOptions options) {
  var accounts = new Accounts(saved: AccountFile.Load(options.Accounts));
  using var server = new AuthenticationServer(new IPEndPoint(IPAddress.Parse(options.Address), options.Port),
    new NetworkOptions(), accounts, Console.WriteLine);
  Console.WriteLine($"Listening on {server.EndPoint}. {ServerCommands.HELP}");
  if (accounts.All.Count == 0) { Console.WriteLine("There are no accounts yet. Add one to let someone in."); }

  var commands = new ServerCommands(server, () => AccountFile.Save(options.Accounts, accounts.All), Console.WriteLine);
  RunLoop(commands.Run, server);
  return 0;
}

static int RunClient(ShowcaseOptions options) {
  using var client = new AuthenticationClient(options.Server, new NetworkOptions(), Console.WriteLine);
  Console.WriteLine($"The server is {options.Server}. {ClientCommands.HELP}");
  RunLoop(new ClientCommands(client, Console.WriteLine).Run, client: client);
  return 0;
}

static void RunLoop(Func<string, bool> run, AuthenticationServer? server = null, AuthenticationClient? client = null) {
  var input = new ConsoleInput();
  var previous = Stopwatch.GetTimestamp();
  while (true) {
    while (input.TryRead(out var line))
      if (!run(line)) { return; }

    var now = Stopwatch.GetTimestamp();
    server?.Update(Stopwatch.GetElapsedTime(previous, now).TotalSeconds);
    client?.Update();
    previous = now;
    Thread.Sleep(5);
  }
}
