// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Tests.Prototypes;

public sealed class ShowcaseRulesTests {
  private const string PROJECT = "src/prototype/Prototype.Lighting/Prototype.Lighting.csproj";
  private const string TESTS = "tests/Prototype.Lighting.Tests/Prototype.Lighting.Tests.csproj";
  private const string PAGE = "wiki/prototypes/lighting/Home.md";

  [Fact]
  public void AcceptsAShowcaseThatFollowsEveryRule() {
    using var tree = Create();
    Assert.Empty(ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void LeavesTheGameAlone() {
    using var tree = Create();
    tree.Write("src/prototype/Prototype.Social.Client/Prototype.Social.Client.csproj",
      ShowcaseTree.Project(["../Prototype.Social.Shared/Prototype.Social.Shared.csproj"]));
    tree.Write("src/prototype/Prototype.Social.Client/Furniture.cs", "// Inventory of the room.");
    Assert.Empty(ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void LeavesTheFontsAlone() {
    using var tree = Create();
    tree.Write("src/prototype/Fonts/License.txt", "Free to use.");
    Assert.Empty(ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void RefusesADirectoryThatIsNotAShowcase() {
    using var tree = Create();
    tree.Write("src/prototype/Lamps/Lamp.cs", "return 0;");
    Assert.Equal(["src/prototype/Lamps is not named Prototype.<Feature>."], ShowcaseRules.Check(tree.Root));
  }

  [Theory]
  [InlineData("../Prototype.Scene/Prototype.Scene.csproj", "Prototype.Scene")]
  [InlineData("../Prototype.Social.Shared/Prototype.Social.Shared.csproj", "Prototype.Social.Shared")]
  public void RefusesAReferenceToAnotherPrototype(string reference, string name) {
    using var tree = Create();
    tree.Write(PROJECT, ShowcaseTree.Project(["../../Sylphie.Graphics/Sylphie.Graphics.csproj", reference]));
    Assert.Contains($"Prototype.Lighting references {name}, which is not a module.", ShowcaseRules.Check(tree.Root),
      StringComparer.Ordinal);
  }

  [Fact]
  public void RefusesTestsThatReferenceAnotherPrototype() {
    using var tree = Create();
    tree.Write(TESTS, ShowcaseTree.Project([
      "../../src/prototype/Prototype.Lighting/Prototype.Lighting.csproj",
      "../../src/prototype/Prototype.Scene/Prototype.Scene.csproj", "../../src/Sylphie.Graphics/Sylphie.Graphics.csproj"
    ]));
    Assert.Equal(["Prototype.Lighting.Tests references Prototype.Scene, which is another prototype."],
      ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void RefusesAModuleThatThePageDoesNotList() {
    using var tree = Create();
    tree.Write(PROJECT, ShowcaseTree.Project([
      "../../Sylphie.Graphics/Sylphie.Graphics.csproj",
      "../../Sylphie.Network/Sylphie.Network.csproj"
    ]));
    Assert.Equal(["Prototype.Lighting references Network, which its page does not list."],
      ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void RefusesAListedModuleThatIsNotReferenced() {
    using var tree = Create();
    tree.Write(PROJECT, ShowcaseTree.Project([]));
    Assert.Equal(["The page of Prototype.Lighting lists Graphics, which it does not reference."],
      ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void ReadsTheModulesOnlyFromTheirTable() {
    using var tree = Create();
    tree.Write(PAGE, "# Lighting\n\n| [Engine](../../Engine.md) | Before |\n\n## Modules\n\n" +
                     "| [Graphics](../../Graphics.md) | Lights |\n\n## Options\n\n| [UI](../../UI.md) | After |\n");
    Assert.Empty(ShowcaseRules.Check(tree.Root));
  }

  [Theory]
  [InlineData("src/prototype/Prototype.Lighting/Lamp.cs", "var roomLight = 1;", "room")]
  [InlineData("src/prototype/Prototype.Lighting/Lamp.cs", "// A piece of Furniture.", "furniture")]
  [InlineData("tests/Prototype.Lighting.Tests/LampTests.cs", "var inventory = 1;", "inventory")]
  [InlineData("wiki/prototypes/lighting/Presets.md", "Como na sala.", "sala")]
  public void RefusesATermOfAGame(string path, string text, string term) {
    using var tree = Create();
    tree.Write(path, text);
    Assert.Equal([$"{path} mentions \"{term}\", which belongs to a game."], ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void DoesNotReadWhatTheBuildWrites() {
    using var tree = Create();
    tree.Write("src/prototype/Prototype.Lighting/obj/Generated.cs", "// room");
    tree.Write("tests/Prototype.Lighting.Tests/bin/Debug/notes.txt", "room");
    Assert.Empty(ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void RefusesAShowcaseWithoutAPage() {
    using var tree = Create();
    tree.Delete("wiki/prototypes/lighting");
    Assert.Equal(["Prototype.Lighting has no page at wiki/prototypes/lighting/Home.md."],
      ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void RefusesAShowcaseWithoutTests() {
    using var tree = Create();
    tree.Delete("tests/Prototype.Lighting.Tests");
    Assert.Equal(["Prototype.Lighting has no tests at tests/Prototype.Lighting.Tests."],
      ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void RefusesProjectsThatAreNotInTheSolution() {
    using var tree = Create();
    tree.Write("Sylphie.slnx", "<Solution />");
    Assert.Equal([$"{PROJECT} is not in Sylphie.slnx.", $"{TESTS} is not in Sylphie.slnx."],
      ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void TheRepositoryFollowsTheRules()
    => Assert.Empty(ShowcaseRules.Check(FindRepository()));

  private static ShowcaseTree Create() {
    var tree = new ShowcaseTree();
    tree.AddShowcase("Lighting", "Graphics");
    return tree;
  }

  private static string FindRepository() {
    var directory = new DirectoryInfo(AppContext.BaseDirectory);
    while (directory is not null &&
           !File.Exists(Path.Combine(directory.FullName, "Sylphie.slnx"))) directory = directory.Parent;

    return directory?.FullName ?? throw new InvalidOperationException("The tests must run inside the repository.");
  }
}
