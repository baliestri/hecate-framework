// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Prototype.Network.Messages;
using Sylphie.Network;

namespace Prototype.Network.Tests;

public sealed class MessageTests {
  private readonly static MessageCatalog _catalog = CounterProtocol.CreateCatalog();

  public static TheoryData<IMessage> Messages
    => [
      new Hello(7), new Welcome(3, 42), new Goodbye("Até logo"), new Add(-CounterProtocol.LARGEST_ADD),
      new CounterChanged(1L << 40, 99), new Ping(long.MaxValue), new Pong(long.MinValue)
    ];

  [Theory]
  [MemberData(nameof(Messages))]
  public void ComesBackEqual(IMessage message)
    => Assert.Equal(message, Decode(message));

  [Theory]
  [InlineData(0)]
  [InlineData(CounterProtocol.LARGEST_ADD + 1)]
  [InlineData(-CounterProtocol.LARGEST_ADD - 1)]
  [InlineData(int.MinValue)]
  public void RefusesAnAmountThatMakesNoSense(int amount)
    => Assert.Throws<ProtocolException>(() => Decode(new Add(amount)));

  // The first two bytes are the size, which the connection reads.
  private static IMessage Decode(IMessage message)
    => _catalog.Decode(_catalog.Encode(message).AsSpan(2));
}
