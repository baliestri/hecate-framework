// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Globalization;
using System.Numerics;
using Sylphie.UI;

namespace Prototype.Interface;

/// <summary>Health, points, actions, a map, notices, and a name that follows something, over a pretended game.</summary>
public sealed class HudPage {
  private const float MARGIN = 24;
  private const float MAP = 200;
  private const float MAP_RANGE = 340;
  private const float ACTION = 92;

  private readonly static (Shape Shape, Vector2 Place)[] _landmarks = [
    (Shape.Diamond, new Vector2(-70, -46)), (Shape.Square, new Vector2(88, 52)), (Shape.Hexagon, new Vector2(-34, 88))
  ];

  private RectangleF _area;
  private float _scale = 1;

  /// <summary>What the page shows.</summary>
  public HudState State { get; } = new();

  private Vector2 Target => new Vector2(_area.X, _area.Y) + State.Target * new Vector2(_area.Width, _area.Height);

  private Vector2 MapCenter
    => new Vector2(_area.Right, _area.Y) + new Vector2(-MARGIN - MAP / 2, MARGIN + MAP / 2) * _scale;

  /// <summary>Advances the game.</summary>
  /// <param name="area">Part of the window where the game is, in pixels.</param>
  /// <param name="scale">Pixels of the window for each one of the interface.</param>
  /// <param name="seconds">Time since the previous frame.</param>
  public void Update(RectangleF area, float scale, float seconds) {
    (_area, _scale) = (area, scale);
    State.Update(seconds);
  }

  /// <summary>Draws the game, which is behind the interface.</summary>
  public void Draw(Canvas canvas)
    => HudField.Draw(canvas, _area, _scale, State.Seconds, Target);

  /// <summary>Composes what is over the game.</summary>
  public Element ComposePage()
    => Compose.Stack(ComposeHealth().Align(Alignment.TopLeft),
        Compose.Column(10, ComposeMap(),
          Compose.Text(Bind.OneWay(() => string.Create(CultureInfo.InvariantCulture, $"{State.Points} points")))
            .Style(ShowcaseTheme.HudTitle).Align(Alignment.Center)).Align(Alignment.TopRight),
        Compose.When(() => State.Health <= HudState.LOW,
          () => Compose.Text("Low health").Style(ShowcaseTheme.HudWarning).Align(Alignment.Top)
            .Transition(ShowcaseTheme.Pop)),
        Compose.Column(8, Compose.ForEach(() => State.Notices, notice => notice.Number, ComposeNotice)).Width(300)
          .Align(Alignment.BottomRight),
        Compose.Row(18, ComposeAction("Hit", Shape.Triangle, State.Hit, () => State.CanHit),
          ComposeAction("Heal", Shape.Hexagon, State.Heal, () => State.CanHeal, () => State.Cooldown),
          ComposeAction("Score", Shape.Star, State.Score)).Align(Alignment.BottomLeft),
        // The place changes in every frame and has no signal.
        Compose.At(Bind.EachFrame<Vector2?>(() => Target - new Vector2(0, (HudField.RADIUS + 4) * _scale)),
          Compose.Text("Target").Style(ShowcaseTheme.HudText)))
      .Style(ShowcaseTheme.Margin);

  private Element ComposeHealth()
    => Compose.Column(6, Compose.Text("Health").Style(ShowcaseTheme.HudText),
      Compose.Stack(
        Compose.Progress(Bind.OneWay(() => (float)State.Health / HudState.MAXIMUM),
          Bind.OneWay(() => State.Health <= HudState.LOW ? ShowcaseTheme.LowHealth : ShowcaseTheme.Health)),
        Compose.Text(Bind.OneWay(() =>
            string.Create(CultureInfo.InvariantCulture, $"{State.Health} / {HudState.MAXIMUM}")))
          .Style(ShowcaseTheme.HudText).Align(Alignment.Center)).Width(360));

  /// <summary>Button with a picture, which is gray when it does nothing and dark for the time that is left.</summary>
  private static Element ComposeAction(string name, Shape shape, Action onClick, Func<bool>? canUse = null,
    Func<float>? getCooldown = null) {
    var picture = Compose.Image(ShapePictures.Get(shape)).Width(ACTION - 36).Height(ACTION - 36)
      .Align(Alignment.Center);
    var cooldown = getCooldown is null
      ? null
      : Compose.Progress(Bind.OneWay(getCooldown), ShowcaseTheme.Cooldown, FillDirection.Clockwise);
    var button = Compose.Button(Compose.Stack(picture, cooldown).Clip(14), onClick).Style(ShowcaseTheme.Action)
      .Width(ACTION).Height(ACTION);
    return Compose.Column(4, canUse is null ? button : button.Enabled(Bind.OneWay(canUse)),
      Compose.Text(name).Style(ShowcaseTheme.HudText).Align(Alignment.Center));
  }

  /// <summary>Round map, whose edge cuts what goes past it.</summary>
  private Element ComposeMap()
    => Compose.Stack(Compose.Stack([
        .. _landmarks.Select(mark => ComposeMark(mark.Shape, 44, () => mark.Place)),
        ComposeMark(Shape.Circle, 30, () => (State.Target - new Vector2(0.5f, 0.5f)) * MAP_RANGE),
        Compose.Stack().Width(14).Height(14).Style(ShowcaseTheme.MapCenter).Align(Alignment.Center)
      ]).Clip(MAP / 2).Style(ShowcaseTheme.Map),
      // In front of what the map shows.
      Compose.Stack().Style(ShowcaseTheme.MapRim)).Width(MAP).Height(MAP);

  private Element ComposeMark(Shape shape, float size, Func<Vector2> getPlace)
    => Compose.At(Bind.EachFrame<Vector2?>(() => MapCenter + (getPlace() + new Vector2(0, size / 2)) * _scale),
      Compose.Image(ShapePictures.Get(shape)).Width(size).Height(size));

  private static Element ComposeNotice(Notice notice)
    => Compose.Text(notice.Text).Style(ShowcaseTheme.HudNotice).Move(ShowcaseTheme.Rearrange)
      .Transition(ShowcaseTheme.Slide);
}
