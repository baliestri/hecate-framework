// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

/// <summary>What the elements show for each binding.</summary>
public sealed class InputPromptTests : IDisposable {
  private readonly ImageFile _image = TestImage.Create();
  private readonly TestPrompts _test;

  public InputPromptTests()
    => _test = new TestPrompts(images: _image);

  private string Name => Path.GetFileNameWithoutExtension(_image.Path);

  public void Dispose()
    => File.Delete(_image.Path);

  [Fact]
  public void ShowsTheKeyAndTheText() {
    Assert.Equal("[E", _test.Show(() => Compose.InputPrompt(TestPrompts.Talk)));
    Assert.Equal("[E[ETalk", _test.Show(() => Compose.InputHint("Talk", TestPrompts.Talk)));
  }

  [Theory]
  [InlineData(GamepadFamily.Generic, "(FaceSouth")]
  [InlineData(GamepadFamily.Xbox, "(XSouth")]
  [InlineData(GamepadFamily.PlayStation, "(Cross")]
  [InlineData(GamepadFamily.Nintendo, "(NSouth")]
  public void EachFamilyHasItsSymbolsAndNames(GamepadFamily family, string expected) {
    _test.UseGamepad(family);
    Assert.Equal(expected, _test.Show(() => Compose.InputPrompt(TestPrompts.Talk)));
  }

  [Fact]
  public void ACombinationShowsTheModifierAndTheButton() {
    Assert.Equal("[Ctrl+[C", _test.Show(() => Compose.InputPrompt(TestPrompts.Copy)));
    _test.Stack.Player.Bindings.Bind(TestPrompts.Copy, Key.X.With(Modifiers.Alt | Modifiers.Shift | Modifiers.Control));
    Assert.Equal("[Ctrl+[Shift+[Alt+[X", _test.Read());
  }

  [Fact]
  public void ADirectionShowsItsFourKeysInTheOrderOfTheKeyboard()
    => Assert.Equal("[W[A[S[D", _test.Show(() => Compose.InputPrompt(TestPrompts.Move)));

  [Fact]
  public void SticksAxesAndTheWheelHaveSymbols() {
    var screen = _test.Stack.Open(() => Compose.InputPrompt(TestPrompts.Turn));
    Assert.Equal("[Q[R", _test.Read());
    _test.Stack.Player.Bindings.Bind(TestPrompts.Turn, AxisBinding.Wheel, AxisBinding.Gamepad(GamepadAxis.LeftY, 1));
    Assert.Equal("[MouseWheel", _test.Read());
    _test.UseGamepad();
    Assert.Equal("(LeftStickY", _test.Read());
    _test.Stack.Screens.Close(screen);
    Assert.Equal("(LeftStick", _test.Show(() => Compose.InputPrompt(TestPrompts.Move)));
  }

  [Fact]
  public void ATriggerIsTheSameAsAnAxisAndAsAButton() {
    _test.UseGamepad();
    _test.Stack.Player.Bindings.Bind(TestPrompts.Turn, AxisBinding.Gamepad(GamepadAxis.LeftTrigger, 1));
    Assert.Equal("(XLeftTrigger", _test.Show(() => Compose.InputPrompt(TestPrompts.Turn)));
    _test.Prompts.Symbols =
      PromptSymbols.Default.With(GamepadFamily.Xbox, GamepadAxis.LeftTrigger, new InputSymbol(_image, true));
    Assert.Equal($"({Name}", _test.Read());
    Assert.Equal($"({Name}({Name}", _test.Show(() => Compose.InputPrompt(TestPrompts.Open)));
  }

  [Fact]
  public void AScreenOfControlsShowsEverythingOfOneDevice() {
    Assert.Equal("[W[A[S[D/[ArrowUp[ArrowLeft[ArrowDown[ArrowRight",
      _test.Show(() => Compose.InputBindings(TestPrompts.Move, InputDevice.KeyboardAndMouse)));
    Assert.Equal("(LeftStick", ShowAlone(TestPrompts.Move, InputDevice.Gamepad));
    Assert.Equal("[Q[R/[MouseWheel", ShowAlone(TestPrompts.Turn, InputDevice.KeyboardAndMouse));
    Assert.Equal("(RightStickX/(GLeftTrigger", ShowAlone(TestPrompts.Turn, InputDevice.Gamepad));
    Assert.Equal("[Ctrl+[C/[Back", ShowAlone(TestPrompts.Copy, InputDevice.KeyboardAndMouse));
  }

  [Fact]
  public void WhatLooksTheSameAppearsOnce()
    => Assert.Equal("[Enter/[O",
      _test.Show(() => Compose.InputBindings(TestPrompts.Open, InputDevice.KeyboardAndMouse)));

  [Fact]
  public void ABindingOfBothDevicesAppearsWhole() {
    _test.Stack.Player.Bindings.Bind(TestPrompts.Move,
      StickBinding.Buttons(Key.W, Key.S, GamepadButton.DpadLeft, GamepadButton.DpadRight));
    const string WHOLE = "[W(DpadLeft[S(DpadRight";
    Assert.Equal(WHOLE, _test.Show(() => Compose.InputPrompt(TestPrompts.Move)));
    Assert.Equal(WHOLE, ShowAlone(TestPrompts.Move, InputDevice.KeyboardAndMouse));
    Assert.Equal(WHOLE, ShowAlone(TestPrompts.Move, InputDevice.Gamepad));
    _test.Stack.Player.Bindings.Bind(TestPrompts.Turn, AxisBinding.Buttons(GamepadButton.LeftShoulder, Key.R, 1));
    Assert.Equal("(GLeftShoulder[R", ShowAlone(TestPrompts.Turn, InputDevice.Gamepad));
  }

  [Fact]
  public void WithoutASymbolEverythingHasAName() {
    _test.Prompts.Symbols = PromptSymbols.Empty;
    Assert.Equal("[Q[R/[Wheel", ShowAlone(TestPrompts.Turn, InputDevice.KeyboardAndMouse));
    Assert.Equal("(Rightstick/(GLeftTrigger", ShowAlone(TestPrompts.Turn, InputDevice.Gamepad));
    Assert.Equal("(Leftstick", ShowAlone(TestPrompts.Move, InputDevice.Gamepad));
  }

  [Fact]
  public void WithoutABindingItTakesNoSpace() {
    _test.Stack.Player.Bindings.Unbind(TestPrompts.Talk, InputDevice.KeyboardAndMouse);
    _test.Stack.Open(() => Compose.Row(10, TestScreen.Box(5, 5), Compose.InputHint("Talk", TestPrompts.Talk).Style(
      new Style { Background = Fill.Color(0x0000FF), Padding = 8 }), TestScreen.Box(6, 5)).Align(Alignment.TopLeft));
    Assert.Equal([0, 15], _test.Stack.Draw(0).Select(quad => quad.Area.X));
    _test.Stack.Player.Bindings.Bind(TestPrompts.Talk, Key.T);
    var shown = _test.Stack.Draw(0);
    Assert.True(shown[^1].Area.X > 40);
    _test.Stack.Player.Bindings.Unbind(TestPrompts.Talk, InputDevice.KeyboardAndMouse);
    Assert.Equal([0, 15], _test.Stack.Draw(0).Select(quad => quad.Area.X));
    _test.Stack.Player.Bindings.Bind(TestPrompts.Talk, Key.T);
    Assert.Equal(shown, _test.Stack.Draw(0));
  }

  [Fact]
  public void AKeyIsNeverNarrowerThanTall() {
    _test.Stack.Player.Bindings.Bind(TestPrompts.Talk, Key.I);
    _test.Stack.Open(() => Compose.Row(Compose.InputPrompt(TestPrompts.Talk)).Align(Alignment.TopLeft));
    var key = Assert.Single(_test.Stack.Draw(0), quad => quad.Color == UiColor.FromRgb(TestPrompts.KEY)).Area;
    Assert.Equal(key.Height, key.Width);
    _test.Stack.Player.Bindings.Bind(TestPrompts.Talk, Key.Backspace);
    key = Assert.Single(_test.Stack.Draw(0), quad => quad.Color == UiColor.FromRgb(TestPrompts.KEY)).Area;
    Assert.True(key.Width > key.Height * 2);
  }

  [Fact]
  public void ASquareSymbolStaysRoundWithTheSpaceThatNamesNeed() {
    var prompts = new InputPrompts((_, _) => "W") {
      Key = new Style { Background = Fill.Color(TestPrompts.KEY), Padding = new Padding(10, 2) }
    };
    var stack = new TestStack(null, prompts, TestPrompts.CreatePlayer(), PromptSymbols.Default.Images);
    stack.Player.Bindings.Bind(TestPrompts.Talk, Key.Up);
    stack.Open(() => Compose.Row(Compose.InputPrompt(TestPrompts.Talk)).Align(Alignment.TopLeft));
    var quads = stack.Draw(0);
    var (key, symbol) = (quads[0].Area, quads[1].Area);
    Assert.Equal(key.Height, key.Width);
    Assert.Equal((2, 2), (symbol.X - key.X, symbol.Y - key.Y));
  }

  [Fact]
  public void AMaskHasTheColorOfTheTextAndTheOthersKeepTheirs() {
    _test.Prompts.Symbols = PromptSymbols.Default.With(Key.E, new InputSymbol(_image, true));
    var style = new Style { TextColor = 0xFF0000 };
    _test.Stack.Open(() => Compose.Row(Compose.InputPrompt(TestPrompts.Talk).Style(style)).Align(Alignment.TopLeft));
    var quads = _test.Stack.Draw(0);
    var (key, mask) = (quads[0], quads[1]);
    Assert.Equal(2, quads.Count);
    Assert.Equal(UiColor.FromRgb(0xFF0000), mask.Color);
    Assert.Equal(key.Area.Height - 8, mask.Area.Height);

    _test.Prompts.Symbols = PromptSymbols.Default.With(Key.E, new InputSymbol(_image));
    var whole = Assert.Single(_test.Stack.Draw(0));
    Assert.Equal(Vector4.One, whole.Color);
    Assert.Equal((key.Area.Height, key.Area.Height * 2), (whole.Area.Height, whole.Area.Width));
  }

  [Fact]
  public void AModifierUsesTheSymbolOfItsLeftKey() {
    _test.Prompts.Symbols = PromptSymbols.Default.With(Key.LeftControl, new InputSymbol(_image, true));
    Assert.Equal($"[{Name}+[C", _test.Show(() => Compose.InputPrompt(TestPrompts.Copy)));
  }

  [Fact]
  public void TheGameNamesTheModifiers() {
    var prompts = new InputPrompts((_, _) => "C") { GetModifierLabel = _ => "Strg" };
    var stack = new TestStack(null, prompts, TestPrompts.CreatePlayer(), PromptSymbols.Default.Images);
    stack.Open(() => Compose.InputPrompt(TestPrompts.Copy));
    Assert.Equal("Strg+C", string.Concat(stack.Draw(0).Select(stack.FindCharacter)));
  }

  [Fact]
  public void AStackNeedsToKnowHowToShowThem() {
    var stack = new TestStack();
    var error = Assert.Throws<InvalidOperationException>(() => stack.Open(() => Compose.InputPrompt(TestPrompts.Talk)));
    Assert.Contains("Game/Talk", error.Message, StringComparison.Ordinal);
    stack.Open(() => TestScreen.Box(5, 5));
    Assert.Single(stack.Draw(0));
  }

  [Fact]
  public void ThePointerPassesThroughThem() {
    _test.Stack.Open(() => Compose.InputPrompt(TestPrompts.Talk).Align(Alignment.TopLeft));
    var key = _test.Stack.Draw(0)[0].Area;
    _test.Stack.MovePointer(key.X + key.Width / 2, key.Y + key.Height / 2);
    Assert.False(_test.Stack.Screens.IsPointerOver);
  }

  [Fact]
  public void OneInsideAButtonPressesIt() {
    var count = 0;
    _test.Stack.Open(()
      => Compose.Button(Compose.InputPrompt(TestPrompts.Talk), () => count++).Align(Alignment.TopLeft));
    var key = _test.Stack.Draw(0)[0].Area;
    _test.Stack.MovePointer(key.X + key.Width / 2, key.Y + key.Height / 2);
    _test.Stack.Frame(() => _test.Stack.Input.SetButton(PointerButton.Left, true));
    _test.Stack.Frame(() => _test.Stack.Input.SetButton(PointerButton.Left, false));
    Assert.Equal(1, count);
  }

  [Fact]
  public void OneMayHaveATooltip() {
    _test.Stack.Open(() => Compose.InputPrompt(TestPrompts.Talk).Tooltip(() => TestScreen.Box(5, 5))
      .Align(Alignment.Center));
    var before = _test.Stack.Draw(0);
    _test.Stack.MovePointer(960, 540);
    Assert.Equal(before.Count + 1, _test.Stack.Draw(0.5f).Count);
  }

  [Fact]
  public void InvalidArgumentsAreRefused() {
    Assert.Throws<ArgumentNullException>(() => Compose.InputPrompt(null!));
    Assert.Throws<ArgumentNullException>(() => Compose.InputHint("a", null!));
    Assert.Throws<ArgumentNullException>(() => Compose.InputHint(null!, TestPrompts.Talk));
    Assert.Throws<ArgumentNullException>(() => Compose.InputBindings(null!, InputDevice.Gamepad));
    Assert.Throws<ArgumentNullException>(() => new InputPrompts(null!));
    Assert.Throws<ArgumentNullException>(() => _test.Prompts.Symbols = null!);
    Assert.Throws<ArgumentOutOfRangeException>(() => new InputPrompts((_, _) => "") { Spacing = -1 });
  }

  private string ShowAlone(InputAction action, InputDevice device) {
    var screen = _test.Stack.Open(() => Compose.InputBindings(action, device));
    _test.Stack.Screens.Close(screen);
    // Only the last screen matters, so the others are taken from the beginning of the text.
    var others = _test.Read();
    screen = _test.Stack.Open(() => Compose.InputBindings(action, device));
    var all = _test.Read();
    _test.Stack.Screens.Close(screen);
    return all[others.Length..];
  }
}
