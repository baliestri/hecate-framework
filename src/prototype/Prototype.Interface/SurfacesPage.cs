// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;
using Sylphie.UI;

namespace Prototype.Interface;

/// <summary>What a background can have: corners, gradients, shadows, glows, and cuts.</summary>
public sealed class SurfacesPage {
  private const float WIDTH = 170;
  private const float HEIGHT = 104;
  private const uint TOP = 0x8FA6F2;
  private const uint BOTTOM = 0x4A3F8C;
  private readonly static string[] _names = ["Copper", "Silver", "Gold"];

  private readonly static ProgressStyle _ring = new() {
    Track = new Style { Outline = new Outline(0x10131C, 14), Background = Fill.Color(0, HEIGHT / 2, 0) },
    Fill = new Style { Outline = new Outline(TOP, 14), Background = Fill.Color(0, HEIGHT / 2, 0) }
  };

  private readonly Signal<int> _choice = new(0);
  private readonly Signal<bool> _isLocked = new(false);

  /// <summary>Number of the card that the player chose, from zero.</summary>
  public int Choice => _choice.Value;

  /// <summary>Whether the cards are disabled.</summary>
  public bool IsLocked => _isLocked.Value;

  /// <summary>Composes the page.</summary>
  public Element ComposePage()
    => Compose.Column(16, Compose.Text("Surfaces").Style(ShowcaseTheme.Title),
      ComposeSamples("A radius for each corner", ComposeCorners(24), ComposeCorners(new Corners(24, 24, 0, 0)),
        ComposeCorners(new Corners(52, 0, 52, 0)), ComposeCorners(new Corners(0, 8, 24, 52)),
        ComposeCorners(HEIGHT / 2)),
      ComposeSamples("Gradients, and one that ends invisible", ComposeGradient(FillDirection.Down),
        ComposeGradient(FillDirection.Up), ComposeGradient(FillDirection.Right), ComposeGradient(FillDirection.Left),
        Stripes.PutBehind(ComposeSurface(new Style { Background = Fill.Gradient(TOP, BOTTOM, toOpacity: 0) }))),
      ComposeSamples("Shadows and glows, which take no space",
        ComposeShadow(new Shadow(0x000000, 24, new Vector2(0, 10))),
        ComposeShadow(new Shadow(0x10131C, 0, new Vector2(8, 8))), ComposeShadow(new Shadow(0xF0C460, 22)),
        Stripes.PutBehind(ComposeSurface(ShowcaseTheme.Glass).Width(WIDTH - 44).Height(HEIGHT - 44)
          .Align(Alignment.Center)), ComposePortrait()),
      ComposeSamples("Cuts, a slant, and what is left of the color",
        Compose.Stack(Stripes.PutBehind(Compose.Text("Cut").Style(ShowcaseTheme.Shaded).Align(Alignment.Center)))
          .Clip(new Corners(52, 12, 52, 12)),
        Compose.Progress(0.7f, _ring, FillDirection.Clockwise).Width(HEIGHT).Height(HEIGHT).Align(Alignment.Center),
        Compose.Stack(ComposePicture(new Style()),
          Compose.Progress(0.35f, ShowcaseTheme.Cooldown, FillDirection.Clockwise)).Clip(14),
        ComposeSurface(new Style {
          Background = Fill.Gradient(TOP, BOTTOM), Outline = new Outline(0xC9D2E8, 3), Slant = 0.3f,
          Shadow = new Shadow(0x000000, 18, new Vector2(0, 8))
        }).Width(WIDTH - 32).Height(HEIGHT).Align(Alignment.Center),
        ComposePicture(new Style { Saturation = 0 })),
      Compose.Text("Everything together, in each state").Style(ShowcaseTheme.Caption),
      Compose.Row(24, [
        .. _names.Select(ComposeCard),
        Compose.Button(Bind.OneWay(() => _isLocked.Value ? "Unlock" : "Lock"), () => _isLocked.Value = !_isLocked.Value)
          .Style(ShowcaseTheme.Button).Selected(Bind.OneWay(_isLocked)).Align(Alignment.Left)
      ]));

  private Element ComposeCard(string name, int index)
    => Compose.Button(name, () => _choice.Value = index).Style(ShowcaseTheme.Card).Width(WIDTH)
      .Selected(Bind.OneWay(() => _choice.Value == index)).Enabled(Bind.OneWay(() => !_isLocked.Value));

  private static Element ComposeSamples(string name, params IEnumerable<Element> samples)
    => Compose.Column(12, Compose.Text(name).Style(ShowcaseTheme.Caption),
      Compose.Row(24, samples.Select(sample => Compose.Stack(sample).Width(WIDTH).Height(HEIGHT))));

  private static Element ComposeSurface(Style style)
    => Compose.Stack().Style(style);

  private static Element ComposeCorners(Corners radius)
    => ComposeSurface(new Style { Background = Fill.Color(0x7F96E8, radius), Outline = new Outline(0xC9D2E8, 3) });

  private static Element ComposeGradient(FillDirection direction)
    => ComposeSurface(new Style { Background = Fill.Gradient(TOP, BOTTOM, direction, 14) });

  private static Element ComposeShadow(Shadow shadow)
    => ComposeSurface(new Style { Background = Fill.Gradient(0x5A6790, 0x3C4562, radius: 14), Shadow = shadow });

  private static Element ComposePicture(Style style)
    => ComposeSurface(style with { Background = Fill.Image(ShapePictures.Landscape, radius: 14) });

  /// <summary>Round picture with a glow, which would also appear behind invisible parts of the picture.</summary>
  private static Element ComposePortrait()
    => ComposeSurface(new Style {
      Background = Fill.Image(ShapePictures.Landscape, radius: HEIGHT / 2), Outline = new Outline(0xF2F4F8, 3),
      Shadow = new Shadow(0xF29A6B, 20)
    }).Width(HEIGHT).Height(HEIGHT).Align(Alignment.Center);
}
