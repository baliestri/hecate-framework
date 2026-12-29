// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Sylphie.Core;
using Sylphie.UI;

namespace Prototype.Interface;

/// <summary>Buttons that change what others show, a choice, explanations, and a dialog.</summary>
/// <param name="screens">Screens of the showcase, where the dialog opens.</param>
public sealed class ButtonsPage(ScreenStack screens) {
  private const float SHAPE_SIZE = 104;
  private readonly Signal<Shape> _choice = new(Shape.Circle);
  private readonly Signal<int> _count = new(0);
  private readonly Signal<bool> _isLocked = new(false);

  /// <summary>How many times the player pressed the button.</summary>
  public int Count => _count.Value;

  /// <summary>Shape that the player chose.</summary>
  public Shape Choice => _choice.Value;

  /// <summary>Whether the button that counts is disabled.</summary>
  public bool IsLocked => _isLocked.Value;

  /// <summary>Composes the page.</summary>
  public Element ComposePage()
    => Compose.Column(20, Compose.Text("Buttons").Style(ShowcaseTheme.Title),
      Compose.Text("A button that another one disables, and a dialog").Style(ShowcaseTheme.Caption),
      Compose.Row(12,
        Compose.Button(
          Bind.OneWay(() => string.Create(CultureInfo.InvariantCulture, $"Pressed: {_count.Value}")),
          () => _count.Value++).Style(ShowcaseTheme.Button).Width(220).Enabled(Bind.OneWay(() => !_isLocked.Value)),
        Compose.Button(Bind.OneWay(() => _isLocked.Value ? "Unlock" : "Lock"), () => _isLocked.Value = !_isLocked.Value)
          .Style(ShowcaseTheme.Button).Width(140).Selected(Bind.OneWay(_isLocked)),
        Compose.Button("Start again", AskToStartAgain).Style(ShowcaseTheme.Button)
          .Enabled(Bind.OneWay(() => _count.Value > 0))),
      Compose.Text("One choice among many. Stay at one to read about it").Style(ShowcaseTheme.Caption),
      Compose.Row(12, Enum.GetValues<Shape>().Select(ComposeShape)),
      Compose.Row(16, Compose.Image(Bind.OneWay(() => ShapePictures.Get(_choice.Value))).Width(56).Height(56),
        Compose.Text(Bind.OneWay(() => $"Chosen: {_choice.Value}")).Align(Alignment.Left)));

  private Element ComposeShape(Shape shape)
    => Compose.Button(Compose.Image(ShapePictures.Get(shape)), () => _choice.Value = shape).Width(SHAPE_SIZE)
      .Height(SHAPE_SIZE).Style(ShowcaseTheme.Slot).Selected(Bind.OneWay(() => _choice.Value == shape))
      .Tooltip(() => Compose.Text(Describe(shape)).Style(ShowcaseTheme.Note).Transition(ShowcaseTheme.Fade));

  private static string Describe(Shape shape)
    => shape switch {
      Shape.Circle => "Circle, without corners",
      Shape.Triangle => "Triangle, with 3 corners",
      Shape.Star => "Star, with 10 corners",
      Shape.Hexagon => "Hexagon, with 6 corners",
      var _ => $"{shape}, with 4 corners"
    };

  private void AskToStartAgain()
    => ConfirmDialog.Open(screens, "Count from zero again?", "Start again", () => _count.Value = 0);
}
