// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Tests.Prototypes;

/// <summary>A copy of the parts of the repository that the rules read, in a temporary directory.</summary>
internal sealed class ShowcaseTree : IDisposable {
  public ShowcaseTree() {
    Root = Directory.CreateTempSubdirectory("sylphie-showcases-").FullName;
    Directory.CreateDirectory(Path.Combine(Root, "src", "prototype"));
    Write("Sylphie.slnx", "<Solution />");
  }

  public string Root { get; }

  public void Dispose()
    => Directory.Delete(Root, true);

  /// <summary>Adds a showcase that follows every rule and demonstrates the given modules.</summary>
  public void AddShowcase(string feature, params string[] modules) {
    var name = $"Prototype.{feature}";
    Write($"src/prototype/{name}/{name}.csproj",
      Project(modules.Select(module => $"../../Sylphie.{module}/Sylphie.{module}.csproj")));
    Write($"src/prototype/{name}/Program.cs", "return 0;");
    Write($"tests/{name}.Tests/{name}.Tests.csproj", Project([$"../../src/prototype/{name}/{name}.csproj"]));
    Write($"wiki/prototypes/{feature.ToLowerInvariant()}/Home.md",
      string.Join('\n', [
        "# " + feature, "", "## Modules", "", "| Module | Shows |", "| --- | --- |",
        .. modules.Select(module => $"| [{module}](../../{module}.md) | Something |"), "", "## Options", ""
      ]));
    Write("Sylphie.slnx",
      File.ReadAllText(Path.Combine(Root, "Sylphie.slnx")) +
      $"<Project Path=\"src/prototype/{name}/{name}.csproj\" /><Project Path=\"tests/{name}.Tests/{name}.Tests.csproj\" />");
  }

  /// <summary>Writes a file, replacing the one that is there.</summary>
  public void Write(string path, string text) {
    var file = Path.Combine(Root, path);
    Directory.CreateDirectory(Path.GetDirectoryName(file)!);
    File.WriteAllText(file, text);
  }

  /// <summary>Removes a file or a directory with everything in it.</summary>
  public void Delete(string path) {
    var target = Path.Combine(Root, path);
    if (Directory.Exists(target)) { Directory.Delete(target, true); }
    else { File.Delete(target); }
  }

  /// <summary>Returns a project file with these references.</summary>
  public static string Project(IEnumerable<string> references)
    => $"<Project><ItemGroup>{string.Concat(references.Select(path => $"<ProjectReference Include=\"{path}\" />"))}</ItemGroup></Project>";
}
