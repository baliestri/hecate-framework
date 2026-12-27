// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Prototype.Network.Messages;
using Sylphie.Network;

namespace Prototype.Network;

/// <summary>What the server and the clients agree on.</summary>
public static class CounterProtocol {
  /// <summary>Increases when a message changes. The first message of a client carries it.</summary>
  public const uint VERSION = 1;

  /// <summary>Largest amount that one message adds or takes.</summary>
  public const int LARGEST_ADD = 50;

  /// <summary>Returns the messages with their numbers, which are the same on both sides.</summary>
  public static MessageCatalog CreateCatalog()
    => new MessageCatalog().Register<Hello>(1).Register<Welcome>(2).Register<Goodbye>(3).Register<Add>(4)
      .Register<CounterChanged>(5).Register<Ping>(6).Register<Pong>(7);
}
