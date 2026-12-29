// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Authentication.Tests;

public sealed class AccountsTests {
  private const int ITERATIONS = 1000;
  private const string PASSWORD = "correct-horse";

  private readonly Accounts _accounts = new(ITERATIONS);

  [Fact]
  public void KnowsThePasswordOfAnAccount() {
    Assert.True(_accounts.Add("ana", PASSWORD));
    var account = _accounts.FindOrDecoy("ana");
    Assert.True(account.Matches(PASSWORD));
    Assert.False(account.Matches("correct-mule"));
    Assert.Equal(ITERATIONS, account.Iterations);
  }

  [Fact]
  public void DoesNotKeepThePasswordAndSaltsEachOne() {
    _accounts.Add("ana", PASSWORD);
    _accounts.Add("bia", PASSWORD);
    var (ana, bia) = (_accounts.Find("ana")!, _accounts.Find("bia")!);
    Assert.NotEqual(ana.Salt, bia.Salt);
    Assert.NotEqual(ana.Hash, bia.Hash);
  }

  [Fact]
  public void DoesNotCareAboutTheCaseOfAName() {
    _accounts.Add("Ana", PASSWORD);
    Assert.False(_accounts.Add("ANA", PASSWORD));
    Assert.Equal("Ana", _accounts.Find("aNa")!.Name);
  }

  [Fact]
  public void GivesADecoyThatNothingMatchesForAnUnknownName() {
    var decoy = _accounts.FindOrDecoy("nobody");
    Assert.Null(_accounts.Find("nobody"));
    Assert.False(decoy.Matches(PASSWORD));
    // The check of a name that does not exist costs the same.
    Assert.Equal(ITERATIONS, decoy.Iterations);
  }

  [Fact]
  public void RemovesAnAccount() {
    _accounts.Add("ana", PASSWORD);
    var before = _accounts.Find("ana");
    Assert.True(_accounts.Remove("ANA"));
    Assert.False(_accounts.Remove("ana"));
    _accounts.Add("ana", PASSWORD);
    Assert.NotSame(before, _accounts.Find("ana"));
  }

  [Fact]
  public void ListsTheAccountsByName() {
    _accounts.Add("bia", PASSWORD);
    _accounts.Add("Ana", PASSWORD);
    Assert.Equal(["Ana", "bia"], _accounts.All.Select(account => account.Name), StringComparer.Ordinal);
  }

  [Fact]
  public void StartsWithTheSavedOnes() {
    _accounts.Add("ana", PASSWORD);
    var again = new Accounts(ITERATIONS, _accounts.All);
    Assert.True(again.Find("ana")!.Matches(PASSWORD));
  }

  [Theory]
  [InlineData("a", true)]
  [InlineData("Ana2", true)]
  [InlineData("abcdefgh12345678", true)]
  [InlineData("abcdefgh123456789", false)]
  [InlineData("", false)]
  [InlineData("an a", false)]
  [InlineData("ana!", false)]
  [InlineData("añ", false)]
  public void AcceptsNamesOfLettersAndDigits(string name, bool expected)
    => Assert.Equal(expected, Accounts.IsName(name));

  [Theory]
  [InlineData(7, false)]
  [InlineData(8, true)]
  [InlineData(128, true)]
  [InlineData(129, false)]
  public void AcceptsPasswordsOfSomeSizes(int size, bool expected)
    => Assert.Equal(expected, Accounts.IsPassword(new string('x', size)));

  [Fact]
  public void RefusesAPasswordWithSpaces()
    => Assert.False(Accounts.IsPassword("correct horse"));

  [Theory]
  [InlineData("an a", PASSWORD)]
  [InlineData("ana", "short")]
  public void DoesNotCreateAnAccountThatNobodyCouldUse(string name, string password)
    => Assert.Throws<ArgumentException>(() => _accounts.Add(name, password));
}
