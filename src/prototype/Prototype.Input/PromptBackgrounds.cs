// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using Sylphie.UI;

namespace Prototype.Input;

/// <summary>The same commands over different colors. Nothing changes by itself: each one has the style that fits it.</summary>
public static class PromptBackgrounds {
  private const float WIDTH = 560;
  private const float HEIGHT = 340;
  private const int SHAPES = 90;

  private readonly static uint[] _colors = [0xE0685C, 0xF0C460, 0x5E9F56, 0x5CB8E0, 0xF2F4F8, 0x20242F, 0x9A6BD0];

  private readonly static Style _light = new() { TextColor = 0xF2F4F8 };
  private readonly static Style _dark = new() { TextColor = 0x20242F };

  /// <summary>Groups of the gallery whose symbols have nothing around them, which is where the color matters.</summary>
  private readonly static PromptGroup[] _groups = [
    .. GalleryActions.Groups.Where(group => group.Name is "Mouse" or "Left stick" or "Directional pad")
  ];

  /// <summary>Composes every background.</summary>
  public static Element ComposeTiles()
    => Compose.Grid(3, 20, ComposeTile("Dark", _light, 0x14171F), ComposeTile("Light", _dark, 0xEFE9DA),
      ComposeTile("Colorful", _light, 0xB5475E),
      ComposeTile("Theme of a game", new Style {
        Background = Fill.Color(0x3B1F4F, 18), Outline = new Outline(0xF0C460, 2), Padding = 18, TextColor = 0xF0C460
      }, 0x7A5AA0), ComposeTile("Busy, with nothing behind", _light, null),
      ComposeTile("Busy, with a panel", ShowcaseTheme.Chip, null));

  private static Element ComposeTile(string name, Style style, uint? color)
    => Compose.Column(6, Compose.Text(name).Style(ShowcaseTheme.Caption),
      Compose.Stack(color is null ? ComposeShapes() : null, Compose.Column(16, [
          Compose.Row(22, Compose.InputHint("Open", ExampleActions.Open), Compose.InputHint("Run", ExampleActions.Run),
            Compose.InputHint("Aim", ExampleActions.Aim)),
          .. _groups.Select(group => Compose.Row(16,
            group.Rows[0].Select(action => Compose.InputBindings(action, group.Device))))
        ]).Style(style).Align(Alignment.Center)).Width(WIDTH).Height(HEIGHT)
        .Style(new Style { Background = Fill.Color(color ?? 0x6E8F6A, 8) }));

  /// <summary>Shapes of every color, always in the same places.</summary>
  private static Element ComposeShapes() {
    var random = new Random(6);
    return Compose.Stack(Enumerable.Range(0, SHAPES).Select(index =>
    {
      var size = new SizeF(random.Next(20, 110), random.Next(20, 80));
      var place = new Padding(random.Next((int)(WIDTH - size.Width)), random.Next((int)(HEIGHT - size.Height)), 0, 0);
      return Compose.Stack(Compose.Stack().Width(size.Width).Height(size.Height)
        .Style(new Style { Background = Fill.Color(_colors[index % _colors.Length], 8) })
        .Align(Alignment.TopLeft)).Style(new Style { Padding = place });
    }));
  }
}
