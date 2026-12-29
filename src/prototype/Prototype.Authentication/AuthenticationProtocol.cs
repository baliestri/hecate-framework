// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Prototype.Authentication.Messages;
using Sylphie.Network;

namespace Prototype.Authentication;

/// <summary>What the server and the clients agree on.</summary>
public static class AuthenticationProtocol {
  /// <summary>Increases when a message changes. The first message of a client carries it.</summary>
  public const uint VERSION = 1;

  /// <summary>Returns the messages with their numbers, which are the same on both sides.</summary>
  public static MessageCatalog CreateCatalog()
    => new MessageCatalog().Register<Login>(1).Register<Resume>(2).Register<Logout>(3).Register<AskWho>(4)
      .Register<Accepted>(5).Register<SignedIn>(6).Register<Refused>(7);
}
