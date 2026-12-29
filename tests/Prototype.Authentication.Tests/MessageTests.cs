// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Prototype.Authentication.Messages;
using Sylphie.Network;

namespace Prototype.Authentication.Tests;

public sealed class MessageTests {
  private const string PASSWORD = "correct-horse";
  private const string TICKET = "c2VjcmV0LXRpY2tldC1vZi1ub2JvZHk=";

  private readonly static MessageCatalog _catalog = AuthenticationProtocol.CreateCatalog();

  public static TheoryData<IMessage> Messages
    => [
      new Login(7, "Ana", PASSWORD), new Resume(7, TICKET), new Logout(), new AskWho(), new Accepted("Ana", TICKET),
      new Refused(RefusalReason.Replaced)
    ];

  public static TheoryData<IMessage> Nonsense
    => [
      new Login(1, "", PASSWORD), new Login(1, "an a", PASSWORD), new Login(1, "ana", "short"),
      new Login(1, "ana", new string('x', Accounts.LONGEST_PASSWORD + 1)), new Resume(1, ""),
      new Resume(1, new string('A', 65)), new Accepted("a b", TICKET), new Accepted("ana", ""),
      new SignedIn(["ana", "a b"]), new Refused(default), new Refused((RefusalReason)99)
    ];

  [Theory]
  [MemberData(nameof(Messages))]
  public void ComesBackEqual(IMessage message)
    => Assert.Equal(message, Decode(message));

  [Fact]
  public void GivesTheNamesBackInOrder() {
    var message = Assert.IsType<SignedIn>(Decode(new SignedIn(["Ana", "bia"])));
    Assert.Equal(["Ana", "bia"], message.Names, StringComparer.Ordinal);
    Assert.Empty(Assert.IsType<SignedIn>(Decode(new SignedIn([]))).Names);
  }

  [Theory]
  [MemberData(nameof(Nonsense))]
  public void RefusesWhatMakesNoSense(IMessage message)
    => Assert.Throws<ProtocolException>(() => Decode(message));

  [Fact]
  public void DoesNotShowSecretsInText() {
    var text = $"{new Login(1, "ana", PASSWORD)}{new Resume(1, TICKET)}{new Accepted("ana", TICKET)}";
    Assert.DoesNotContain(PASSWORD, text, StringComparison.Ordinal);
    Assert.DoesNotContain(TICKET, text, StringComparison.Ordinal);
    Assert.Contains("ana", text, StringComparison.Ordinal);
  }

  private static IMessage Decode(IMessage message)
    => _catalog.Decode(_catalog.Encode(message));
}
