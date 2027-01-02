// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Hecate.Tests.Prototypes;

/// <summary>What every showcase in <c>src/prototype</c> must follow, checked from its files.</summary>
internal static partial class ShowcaseRules {
  private const string PREFIX = "Prototype.";

  /// <summary>What the showcases share: their font, and the screen that they load behind.</summary>
  private readonly static string[] _shared = ["Fonts", "Loading"];

  private readonly static string[] _gameTerms =
    ["furniture", "inventory", "room", "social", "mobília", "inventário", "sala"];

  private readonly static string[] _textFiles = ["*.cs", "*.csproj", "*.md", "*.py", "*.sh", "*.txt"];

  /// <summary>Returns one sentence per broken rule, or nothing when every showcase follows them.</summary>
  public static IReadOnlyList<string> Check(string root) {
    var problems = new List<string>();
    var solution = File.ReadAllText(Path.Combine(root, "Hecate.slnx"));
    foreach (var directory in Directory.GetDirectories(Path.Combine(root, "src", "prototype"))
               .Order(StringComparer.Ordinal)) {
      var name = Path.GetFileName(directory);
      if (_shared.Contains(name, StringComparer.Ordinal) ||
          !HasSource(directory)) { continue; }

      if (!name.StartsWith(PREFIX, StringComparison.Ordinal)) {
        problems.Add($"src/prototype/{name} is not named Prototype.<Feature>.");
        continue;
      }

      CheckShowcase(root, name, solution, problems);
    }

    return problems;
  }

  private static void CheckShowcase(string root, string name, string solution, List<string> problems) {
    var feature = name[PREFIX.Length..];
    var source = Path.Combine(root, "src", "prototype", name);
    var tests = Path.Combine(root, "tests", $"{name}.Tests");
    var wiki = Path.Combine(root, "wiki", "prototypes", feature.ToLowerInvariant());
    var page = Path.Combine(wiki, "Home.md");

    var references = ReadReferences(Path.Combine(source, $"{name}.csproj"));
    foreach (var other in references.Where(reference => !IsModule(reference)))
      problems.Add($"{name} references {other}, which is not a module.");

    if (File.Exists(page)) {
      var listed = ReadModules(page);
      var used = references.Where(IsModule).Select(reference => reference["Hecate.".Length..]).ToArray();
      foreach (var module in used.Except(listed, StringComparer.Ordinal))
        problems.Add($"{name} references {module}, which its page does not list.");

      foreach (var module in listed.Except(used, StringComparer.Ordinal))
        problems.Add($"The page of {name} lists {module}, which it does not reference.");
    }
    else { problems.Add($"{name} has no page at wiki/prototypes/{feature.ToLowerInvariant()}/Home.md."); }

    var testProject = Path.Combine(tests, $"{name}.Tests.csproj");
    if (File.Exists(testProject)) {
      foreach (var other in ReadReferences(testProject).Where(reference
                 => !IsModule(reference) && !string.Equals(reference, name, StringComparison.Ordinal)))
        problems.Add($"{name}.Tests references {other}, which is another prototype.");
    }
    else { problems.Add($"{name} has no tests at tests/{name}.Tests."); }

    foreach (var project in new[] { $"src/prototype/{name}/{name}.csproj", $"tests/{name}.Tests/{name}.Tests.csproj" })
      if (!solution.Contains($"\"{project}\"", StringComparison.Ordinal)) {
        problems.Add($"{project} is not in Hecate.slnx.");
      }

    foreach (var file in new[] { source, tests, wiki }.Where(Directory.Exists).SelectMany(ListTextFiles)) {
      var text = File.ReadAllText(file);
      foreach (var term in _gameTerms.Where(term => text.Contains(term, StringComparison.OrdinalIgnoreCase)))
        problems.Add(
          $"{Path.GetRelativePath(root, file).Replace('\\', '/')} mentions \"{term}\", which belongs to a game.");
    }
  }

  private static bool IsModule(string reference)
    => reference.StartsWith("Hecate.", StringComparison.Ordinal);

  private static string[] ReadReferences(string project)
    => File.Exists(project)
      ? [
        .. XDocument.Load(project).Descendants("ProjectReference")
          .Select(element => Path.GetFileNameWithoutExtension(element.Attribute("Include")!.Value.Replace('\\', '/')))
      ]
      : [];

  /// <summary>The modules are the links in the first column of the table under the <c>## Modules</c> heading.</summary>
  private static string[] ReadModules(string page) {
    var lines = File.ReadAllLines(page).SkipWhile(line => !string.Equals(line, "## Modules", StringComparison.Ordinal))
      .Skip(1);
    return [
      .. lines.TakeWhile(line => !line.StartsWith("## ", StringComparison.Ordinal))
        .Select(line => ModuleCell().Match(line)).Where(match => match.Success)
        .Select(match => match.Groups["module"].Value)
    ];
  }

  /// <summary>Git leaves the output of the build behind when it removes a prototype.</summary>
  private static bool HasSource(string directory)
    => Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories).Any(file => IsSource(directory, file));

  private static IEnumerable<string> ListTextFiles(string directory)
    => _textFiles.SelectMany(pattern => Directory.EnumerateFiles(directory, pattern, SearchOption.AllDirectories))
      .Where(file => IsSource(directory, file));

  private static bool IsSource(string directory, string file)
    => !Path.GetRelativePath(directory, file).Replace('\\', '/').Split('/').Any(part => part is "bin" or "obj");

  [GeneratedRegex(@"^\|\s*\[(?<module>\w+)\]\(", RegexOptions.ExplicitCapture | RegexOptions.NonBacktracking)]
  private static partial Regex ModuleCell();
}
