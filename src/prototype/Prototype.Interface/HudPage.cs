// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Globalization;
using System.Numerics;
using Sylphie.UI;

namespace Prototype.Interface;

/// <summary>Health, points, notices, and a name that follows something, over a pretended game.</summary>
public sealed class HudPage {
  private const int SEGMENTS = 10;
  private const float RADIUS = 44;
  private RectangleF _area;
  private float _scale = 1;

  /// <summary>What the page shows.</summary>
  public HudState State { get; } = new();

  private Vector2 Target => new Vector2(_area.X, _area.Y) + State.Target * new Vector2(_area.Width, _area.Height);

  /// <summary>Advances the game.</summary>
  /// <param name="area">Part of the window where the game is, in pixels.</param>
  /// <param name="scale">Pixels of the window for each one of the interface.</param>
  /// <param name="seconds">Time since the previous frame.</param>
  public void Update(RectangleF area, float scale, float seconds) {
    (_area, _scale) = (area, scale);
    State.Update(seconds);
  }

  /// <summary>Draws the game, which is behind the interface.</summary>
  public void Draw(Canvas canvas) {
    ArgumentNullException.ThrowIfNull(canvas);
    var radius = RADIUS * _scale;
    canvas.Fill(_area, UiColor.FromRgb(0x33485A), 16 * _scale);
    canvas.Fill(new RectangleF(Target.X - radius, Target.Y - radius, radius * 2, radius * 2),
      UiColor.FromRgb(0xF0C460), radius);
  }

  /// <summary>Composes what is over the game.</summary>
  public Element ComposePage()
    => Compose.Stack(ComposeHealth().Align(Alignment.TopLeft),
        Compose.Text(Bind.OneWay(() => string.Create(CultureInfo.InvariantCulture, $"Points: {State.Points}")))
          .Style(ShowcaseTheme.Panel).Align(Alignment.TopRight),
        Compose.When(() => State.Health <= HudState.LOW,
          () => Compose.Text("Low health").Style(ShowcaseTheme.Warning).Align(Alignment.Top)
            .Transition(ShowcaseTheme.Pop)),
        Compose.Column(8, Compose.ForEach(() => State.Notices, notice => notice.Number, ComposeNotice)).Width(220)
          .Align(Alignment.BottomRight),
        Compose.Row(12, Compose.Button("Hit", State.Hit).Style(ShowcaseTheme.Button),
          Compose.Button("Heal", State.Heal).Style(ShowcaseTheme.Button),
          Compose.Button("Score", State.Score).Style(ShowcaseTheme.Button)).Align(Alignment.BottomLeft),
        // The place changes in every frame and has no signal.
        Compose.At(Bind.EachFrame<Vector2?>(() => Target - new Vector2(0, (RADIUS + 8) * _scale)),
          Compose.Text("Target").Style(ShowcaseTheme.Note)))
      .Style(ShowcaseTheme.Margin);

  private Element ComposeHealth()
    => Compose.Column(10,
      Compose.Text(Bind.OneWay(() => string.Create(CultureInfo.InvariantCulture, $"Health: {State.Health}"))),
      Compose.Row(4, Enumerable.Range(0, SEGMENTS).Select(ComposeSegment))).Style(ShowcaseTheme.Panel);

  private Element ComposeSegment(int index)
    => Compose.Stack().Width(26).Height(18).Style(Bind.OneWay(() =>
      State.Health <= index * HudState.MAXIMUM / SEGMENTS ? ShowcaseTheme.EmptySegment
      : State.Health <= HudState.LOW ? ShowcaseTheme.LowSegment : ShowcaseTheme.FullSegment));

  private static Element ComposeNotice(Notice notice)
    => Compose.Text(notice.Text).Style(ShowcaseTheme.Note).Move(ShowcaseTheme.Rearrange)
      .Transition(ShowcaseTheme.Slide);
}
