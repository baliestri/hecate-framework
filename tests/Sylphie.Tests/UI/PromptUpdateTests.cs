// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Core;
using Sylphie.Input;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

/// <summary>When the commands on the screen change.</summary>
public sealed class PromptUpdateTests : IDisposable {
  private readonly ImageFile _image = TestImage.Create();
  private readonly TestPrompts _test;

  public PromptUpdateTests()
    => _test = new TestPrompts(images: _image);

  private ActionBindings Bindings => _test.Stack.Player.Bindings;

  public void Dispose()
    => File.Delete(_image.Path);

  [Fact]
  public void FollowsTheDevice() {
    Assert.Equal("[E", ShowTalk());
    _test.UseGamepad(GamepadFamily.PlayStation);
    Assert.Equal("(Cross", _test.Read());
    _test.Stack.Press(Key.LeftShift);
    Assert.Equal("[E", _test.Read());
  }

  [Fact]
  public void FollowsTheController() {
    ShowTalk();
    _test.UseGamepad(GamepadFamily.PlayStation);
    _test.UseGamepad(GamepadFamily.Nintendo);
    Assert.Equal("(NSouth", _test.Read());
    _test.Stack.Frame(() => _test.Stack.Input.SetGamepad(false));
    Assert.Equal("[E", _test.Read());
  }

  [Fact]
  public void FollowsTheFamilyThatThePlayerPrefers() {
    ShowTalk();
    _test.UseGamepad();
    _test.Stack.Player.PreferredGamepadFamily = GamepadFamily.PlayStation;
    Assert.Equal("(Cross", _test.Read());
    _test.Stack.Player.PreferredGamepadFamily = GamepadFamily.Nintendo;
    Assert.Equal("(NSouth", _test.Read());
    _test.Stack.Player.PreferredGamepadFamily = null;
    Assert.Equal("(XSouth", _test.Read());
  }

  [Fact]
  public void FollowsEveryChangeOfTheBindings() {
    ShowTalk();
    var saved = Bindings.Save();
    Bindings.Bind(TestPrompts.Talk, Key.T);
    Assert.Equal("[T", _test.Read());
    Bindings.Reset(TestPrompts.Talk);
    Assert.Equal("[E", _test.Read());
    Bindings.Bind(TestPrompts.Talk, Key.T);
    Bindings.ResetAll();
    Assert.Equal("[E", _test.Read());
    Bindings.Unbind(TestPrompts.Talk, InputDevice.KeyboardAndMouse);
    Assert.Equal("", _test.Read());
    Bindings.Load(saved);
    Assert.Equal("[E", _test.Read());
    Assert.Throws<FormatException>(() => Bindings.Load("{"));
    Assert.Equal("[E", _test.Read());
  }

  [Fact]
  public void AnActionThatLosesItsKeyAlsoChanges() {
    ShowTalk();
    Bindings.Bind(TestPrompts.Open, Key.E);
    Assert.Equal("", _test.Read());
  }

  [Fact]
  public void FollowsTheLayoutOfTheKeyboard() {
    ShowTalk();
    _test.Layout = "x";
    Assert.Equal("[E", _test.Read());
    _test.Stack.Input.ChangeLayout();
    Assert.Equal("[xE", _test.Read());
  }

  [Fact]
  public void FollowsTheSymbols() {
    ShowTalk();
    _test.Prompts.Symbols = PromptSymbols.Default.With(Key.E, new InputSymbol(_image, true));
    Assert.Equal($"[{Path.GetFileNameWithoutExtension(_image.Path)}", _test.Read());
    _test.Prompts.Symbols = _test.Prompts.Symbols.With(Key.E, null);
    Assert.Equal("[E", _test.Read());
  }

  [Fact]
  public void AnImageOutOfTheAtlasIsRefusedAndThePreviousSetStays() {
    ShowTalk();
    var before = _test.Stack.Draw(0).ToArray();
    // The screen does not even show this one.
    _test.Prompts.Symbols =
      PromptSymbols.Default.With(GamepadFamily.Xbox, GamepadButton.East, new InputSymbol(new ImageFile("other.png")));
    Assert.Contains("other.png", Assert.Throws<InvalidOperationException>(() => _test.Stack.Draw(0)).Message,
      StringComparison.Ordinal);
    Assert.Throws<InvalidOperationException>(() => _test.Stack.Draw(0));
    Assert.Equal(before, _test.Stack.DrawAgain());
    _test.Prompts.Symbols = PromptSymbols.Empty;
    Assert.Equal("[E", _test.Read());
  }

  [Fact]
  public void AnotherPlayerWithTheSameRevisionsHasTheirOwnBindings() {
    var other = TestPrompts.CreatePlayer();
    other.Bindings.Bind(TestPrompts.Talk, Key.P);
    Bindings.Bind(TestPrompts.Talk, Key.T);
    Assert.Equal(other.Bindings.Revision, Bindings.Revision);
    Assert.Equal("[T", ShowTalk());
    _test.Stack.Player = other;
    Assert.Equal("[P", _test.Read());
  }

  [Fact]
  public void WhatAppearsWithoutAnyChangeIsAlreadyRight() {
    var isShown = new Signal<bool>(false);
    _test.Read();
    _test.Read();
    _test.Stack.Open(() => Compose.When(() => isShown.Value, () => Compose.InputPrompt(TestPrompts.Talk)));
    Assert.Equal("", _test.Read());
    isShown.Value = true;
    Assert.Equal("[E", _test.Read());
    isShown.Value = false;
    Assert.Equal("", _test.Read());
    isShown.Value = true;
    Assert.Equal("[E", _test.Read());
  }

  [Fact]
  public void AScreenThatOpensAgainIsRight() {
    var screen = new Screen(() => Compose.InputPrompt(TestPrompts.Talk));
    _test.Stack.Screens.Open(screen);
    Assert.Equal("[E", _test.Read());
    _test.Stack.Screens.Close(screen);
    Assert.Equal("", _test.Read());
    _test.Stack.Screens.Open(screen);
    Assert.Equal("[E", _test.Read());
  }

  [Fact]
  public void AnElementThatEntersAgainIsRight() {
    var element = Compose.InputPrompt(TestPrompts.Talk);
    var isShown = new Signal<bool>(true);
    _test.Stack.Open(() => Compose.When(() => isShown.Value, () => element));
    Assert.Equal("[E", _test.Read());
    isShown.Value = false;
    Assert.Equal("", _test.Read());
    isShown.Value = true;
    Assert.Equal("[E", _test.Read());
  }

  [Fact]
  public void ATooltipShowsThem() {
    _test.Stack.Open(() => TestScreen.Box(100, 100).Tooltip(() => Compose.InputPrompt(TestPrompts.Talk))
      .Align(Alignment.Center));
    _test.Stack.MovePointer(960, 540);
    _test.Stack.Draw(0.5f);
    Assert.Equal("#[E", _test.Read());
    Bindings.Bind(TestPrompts.Talk, Key.T);
    Assert.Equal("#[T", _test.Read());
  }

  [Fact]
  public void WhatThePlayerDragsShowsThem() {
    _test.Stack.Open(() => TestScreen.Box(100, 100).Drag(() => "value", _ => Compose.InputPrompt(TestPrompts.Talk))
      .Align(Alignment.TopLeft));
    _test.Stack.MovePointer(50, 50);
    _test.Stack.Frame(() => _test.Stack.Input.SetButton(PointerButton.Left, true));
    _test.Stack.MovePointer(300, 300);
    Assert.Equal("#[E", _test.Read());
  }

  [Fact]
  public void ACommandChangedByAButtonOfTheScreenIsRightInTheSameFrame() {
    _test.Stack.Open(() => Compose.Column(Compose.Button("x", () => Bindings.Bind(TestPrompts.Talk, Key.T)),
      Compose.InputPrompt(TestPrompts.Talk)), true);
    _test.Stack.Frame(() => _test.Stack.Input.SetKey(Key.Enter, true));
    Assert.Equal("x[T", _test.ReadLast());
  }

  [Fact]
  public void WhileNothingChangesThereIsNoGarbage() {
    _test.Stack.Open(() => Compose.Column(Compose.InputHint("Talk", TestPrompts.Talk),
      Compose.InputPrompt(TestPrompts.Copy), Compose.InputBindings(TestPrompts.Move, InputDevice.KeyboardAndMouse),
      Compose.InputBindings(TestPrompts.Turn, InputDevice.Gamepad)));
    var before = _test.Read();
    Assert.Equal(0, TestLook.MeasureGarbage(_ => _test.Stack.Draw(0.01f)));
    Assert.Equal(before, _test.Read());
  }

  private string ShowTalk()
    => _test.Show(() => Compose.InputPrompt(TestPrompts.Talk));
}
