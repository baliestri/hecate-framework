// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Authentication.Tests;

public sealed class AccountFileTests : IDisposable {
  private const string PASSWORD = "correct-horse";

  private readonly string _directory = Directory.CreateTempSubdirectory("sylphie-accounts-").FullName;

  public void Dispose()
    => Directory.Delete(_directory, true);

  [Fact]
  public void HasNoAccountsBeforeTheFirstSave()
    => Assert.Empty(AccountFile.Load(Path.Combine(_directory, "accounts.json")));

  [Fact]
  public void GivesBackWhatWasSaved() {
    var file = Path.Combine(_directory, "accounts.json");
    var accounts = new Accounts(1000);
    accounts.Add("Ana", PASSWORD);
    AccountFile.Save(file, accounts.All);
    var loaded = Assert.Single(AccountFile.Load(file));
    Assert.Equal("Ana", loaded.Name);
    Assert.Equal(1000, loaded.Iterations);
    Assert.True(loaded.Matches(PASSWORD));
    Assert.DoesNotContain(PASSWORD, File.ReadAllText(file), StringComparison.Ordinal);
  }

  [Fact]
  public void ReplacesTheFileAndCreatesItsDirectory() {
    var file = Path.Combine(_directory, "new", "accounts.json");
    var accounts = new Accounts(1000);
    accounts.Add("ana", PASSWORD);
    AccountFile.Save(file, accounts.All);
    accounts.Remove("ana");
    AccountFile.Save(file, accounts.All);
    Assert.Empty(AccountFile.Load(file));
    Assert.Equal([file], Directory.GetFiles(Path.GetDirectoryName(file)!), StringComparer.Ordinal);
  }

  [Theory]
  [InlineData("")]
  [InlineData("not json")]
  [InlineData("null")]
  [InlineData("{}")]
  [InlineData("""{"version":2,"accounts":[]}""")]
  [InlineData("""{"version":1,"accounts":[null]}""")]
  [InlineData("""{"version":1,"accounts":[{"name":"ana"}]}""")]
  public void RefusesAFileThatIsNotOfAccounts(string content) {
    var file = Write(content);
    var error = Assert.Throws<InvalidDataException>(() => AccountFile.Load(file));
    Assert.Contains(file, error.Message, StringComparison.Ordinal);
    Assert.Equal(content, File.ReadAllText(file));
  }

  [Theory]
  [InlineData("an a", 16, 32, 1000)]
  [InlineData("ana", 15, 32, 1000)]
  [InlineData("ana", 16, 31, 1000)]
  [InlineData("ana", 16, 32, 0)]
  [InlineData("ana", 16, 32, int.MaxValue)]
  public void RefusesAnAccountThatMakesNoSense(string name, int salt, int hash, int iterations)
    => Assert.Throws<InvalidDataException>(() => AccountFile.Load(Write(
      $$"""{"version":1,"accounts":[{{Entry(name, salt, hash, iterations)}}]}""")));

  [Fact]
  public void RefusesTheSameNameTwice()
    => Assert.Throws<InvalidDataException>(() => AccountFile.Load(Write(
      $$"""{"version":1,"accounts":[{{Entry("ana", 16, 32, 1)}},{{Entry("ANA", 16, 32, 1)}}]}""")));

  private static string Entry(string name, int salt, int hash, int iterations)
    => $$"""
      {"name":"{{name}}","salt":"{{Convert.ToBase64String(new byte[salt])}}",
      "hash":"{{Convert.ToBase64String(new byte[hash])}}","iterations":{{iterations}}}
      """;

  private string Write(string content) {
    var file = Path.Combine(_directory, "accounts.json");
    File.WriteAllText(file, content);
    return file;
  }
}
