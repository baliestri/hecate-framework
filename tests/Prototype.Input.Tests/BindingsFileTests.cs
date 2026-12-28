// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Prototype.Input.Tests;

public sealed class BindingsFileTests : IDisposable {
  private readonly string _directory = Directory.CreateTempSubdirectory("sylphie-input-").FullName;
  private readonly PlayerInput _player = ShowcaseActions.CreatePlayer(new InputState());

  private string Path => System.IO.Path.Combine(_directory, "new", "input.json");

  public void Dispose()
    => Directory.Delete(_directory, true);

  [Fact]
  public void StartsWithTheDefaultsWithoutAFile() {
    Assert.Null(new BindingsFile(Path).Load(_player.Bindings));
    Assert.False(File.Exists(Path));
  }

  [Fact]
  public void KeepsTheChoices() {
    _player.Bindings.Bind(PieceActions.Jump, Key.K.With(Modifiers.Shift));
    Assert.Null(new BindingsFile(Path).Save(_player.Bindings));
    var other = ShowcaseActions.CreatePlayer(new InputState());
    Assert.Null(new BindingsFile(Path).Load(other.Bindings));
    Assert.Equal([Key.K.With(Modifiers.Shift), GamepadButton.South], other.Bindings.Get(PieceActions.Jump).ToHashSet());
    Assert.Equal([Path], Directory.GetFiles(System.IO.Path.GetDirectoryName(Path)!));
  }

  [Fact]
  public void AnInvalidFileGivesAWarningAndStaysAsItIs() {
    Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
    File.WriteAllText(Path, "{ broken");
    Assert.Contains(Path, new BindingsFile(Path).Load(_player.Bindings), StringComparison.Ordinal);
    Assert.Equal(PieceActions.Jump.Defaults, _player.Bindings.Get(PieceActions.Jump));
    Assert.Equal("{ broken", File.ReadAllText(Path));
  }

  [Fact]
  public void TellsWhenItCannotSave() {
    var blocked = System.IO.Path.Combine(_directory, "file");
    File.WriteAllText(blocked, "");
    Assert.NotNull(new BindingsFile(System.IO.Path.Combine(blocked, "input.json")).Save(_player.Bindings));
  }
}
