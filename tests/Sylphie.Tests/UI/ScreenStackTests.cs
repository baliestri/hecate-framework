// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Sylphie.Core;
using Sylphie.Input;
using Sylphie.UI;
using static Sylphie.Tests.UI.TestScreen;
using Fill = Sylphie.UI.Fill;

namespace Sylphie.Tests.UI;

public sealed class ScreenStackTests {
  private readonly TestStack _stack = new();
  private int _clicks;

  [Fact]
  public void AClickGoesDownAndUpOverTheSameButton() {
    _stack.Open(() => Compose.Column(CreateButton(), CreateButton()).Align(Alignment.TopLeft));
    _stack.Click(50, 20);
    Assert.Equal(1, _clicks);
    _stack.Frame(() => _stack.Input.SetButton(PointerButton.Left, true));
    _stack.MovePointer(50, 60);
    _stack.Frame(() => _stack.Input.SetButton(PointerButton.Left, false));
    Assert.Equal(1, _clicks);
  }

  [Fact]
  public void AClickInsideOneFrameCounts() {
    _stack.Open(CreateButton);
    _stack.MovePointer(50, 20);
    _stack.Frame(() =>
    {
      _stack.Input.SetButton(PointerButton.Left, true);
      _stack.Input.SetButton(PointerButton.Left, false);
    });
    Assert.Equal(1, _clicks);
  }

  [Fact]
  public void ALostWindowCancelsTheClick() {
    _stack.Open(CreateButton);
    _stack.MovePointer(50, 20);
    _stack.Frame(() => _stack.Input.SetButton(PointerButton.Left, true));
    _stack.Frame(_stack.Input.ReleaseAll);
    _stack.Frame(() => _stack.Input.SetButton(PointerButton.Left, false));
    Assert.Equal(0, _clicks);
  }

  [Fact]
  public void DisabledControlsStopThePointerWithoutAnswering() {
    var isEnabled = new Signal<bool>(false);
    _stack.Open(() => Compose.Stack(CreateButton(), Compose.Column(CreateButton()).Enabled(Bind.OneWay(isEnabled))));
    _stack.Click(50, 20);
    Assert.Equal((0, true), (_clicks, _stack.Screens.IsPointerOver));
    isEnabled.Value = true;
    _stack.Click(50, 20);
    Assert.Equal(1, _clicks);
  }

  [Fact]
  public void NothingPassesThroughAModalScreen() {
    _stack.Open(CreateButton);
    var menu = _stack.Open(() => Box(10, 10).Align(Alignment.Center), true);
    _stack.Click(50, 20);
    Assert.Equal((0, true), (_clicks, _stack.Screens.IsPointerOver));
    _stack.Screens.Close(menu);
    _stack.Click(50, 20);
    Assert.Equal((1, false), (_clicks, menu.IsOpen));
    _stack.Screens.Close(menu);
  }

  [Fact]
  public void OnlyWhatIsDrawnStopsThePointer() {
    _stack.Open(() => Compose.Stack(Compose.Column(Compose.Text("a")), Box(10, 10).Align(Alignment.TopRight),
      Compose.Column(Box(10, 10)).IgnorePointer(), Compose.At((Vector2?)null, Box(1900, 1000))));
    _stack.MovePointer(1915, 5);
    Assert.True(_stack.Screens.IsPointerOver);
    _stack.MovePointer(5, 5);
    Assert.False(_stack.Screens.IsPointerOver);
    _stack.MovePointer(900, 500);
    Assert.False(_stack.Screens.IsPointerOver);
  }

  [Fact]
  [SuppressMessage("ReSharper", "AccessToModifiedClosure",
    Justification = "The action runs after the variable has the screen.")]
  public void AnActionMayReplaceItsScreenAndShowsItInTheSameFrame() {
    Screen? first = null;
    first = _stack.Open(() => Compose.Button("a", () =>
    {
      _stack.Screens.Close(first!);
      _stack.Screens.Open(new Screen(() => Box(30, 30)));
    }).Width(100).Height(40));
    _stack.MovePointer(50, 20);
    var quads = _stack.Frame(() =>
    {
      _stack.Input.SetButton(PointerButton.Left, true);
      _stack.Input.SetButton(PointerButton.Left, false);
    });
    Assert.Equal(30, Assert.Single(quads).Area.Width);
  }

  [Fact]
  public void AnErrorInAnActionDoesNotRepeat() {
    _stack.Open(() => Compose.Button("a", () => throw new FormatException()).Width(100).Height(40));
    Assert.Throws<FormatException>(() => _stack.Click(50, 20));
    _stack.Frame(() => _stack.Input.SetButton(PointerButton.Left, false));
  }

  [Fact]
  public void StatesChangeTheStyleInOrder() {
    var (isSelected, isEnabled) = (new Signal<bool>(false), new Signal<bool>(true));
    _stack.Open(() => Compose.Button(Compose.Stack(), () => { }).Width(100).Height(40).Style(new Style {
      Background = Fill.Color(1), Selected = new StyleVariation { Background = Fill.Color(2) },
      Hovered = new StyleVariation { Background = Fill.Color(3) },
      Pressed = new StyleVariation { Background = Fill.Color(4) },
      Disabled = new StyleVariation { Background = Fill.Color(5) }
    }).Selected(Bind.OneWay(isSelected)).Enabled(Bind.OneWay(isEnabled)));
    Assert.Equal(1, GetColor(_stack.Frame()));
    isSelected.Value = true;
    Assert.Equal(2, GetColor(_stack.Frame()));
    Assert.Equal(3, GetColor(_stack.MovePointer(50, 20)));
    Assert.Equal(4, GetColor(_stack.Frame(() => _stack.Input.SetButton(PointerButton.Left, true))));
    // Leaving the button shows that letting go will not click.
    Assert.Equal(2, GetColor(_stack.MovePointer(500, 20)));
    isEnabled.Value = false;
    Assert.Equal(5, GetColor(_stack.MovePointer(50, 20)));
  }

  [Fact]
  public void AStateCanChangeTheSizeInTheSameFrame() {
    _stack.Open(() => Compose.Button(Compose.Stack(), () => { }).Align(Alignment.TopLeft).Style(new Style {
      Background = Fill.Color(1), Padding = 10, Hovered = new StyleVariation { Padding = 20 }
    }));
    Assert.Equal(40, Assert.Single(_stack.MovePointer(5, 5)).Area.Width);
  }

  private Element CreateButton()
    => Compose.Button("a", () => _clicks++).Width(100).Height(40);

  /// <summary>Returns the blue of the only rectangle, as an integer.</summary>
  private static int GetColor(IReadOnlyList<UiQuad> quads)
    => (int)MathF.Round(Assert.Single(quads).Color.Z * 255);
}
