// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Input;

/// <summary>Commands in the places where games show them. They follow the device in use.</summary>
public static class PromptExamples {
  private const float WIDTH = 820;
  private const float HEIGHT = 360;

  /// <summary>Composes the four examples.</summary>
  public static Element ComposeScenes()
    => Compose.Grid(2, 20, ComposeExploring(), ComposeTutorial(), ComposeAction(), ComposeMenu());

  /// <summary>What is near the character, and the usual commands at the bottom.</summary>
  private static Element ComposeExploring()
    => ComposeScene("Near something", 0x4A6B8A, 0x5E7F56,
      ComposeBox(0x8A5A44, 150, 170, new Padding(0, 0, 200, 80), Alignment.Bottom),
      ComposeBox(0x4B2F26, 54, 90, new Padding(0, 0, 200, 80), Alignment.Bottom),
      ComposeBox(0xF0C460, 36, 60, new Padding(60, 0, 0, 80), Alignment.Bottom),
      ComposeOver(new Padding(0, 0, 200, 184), Hint("Open", ExampleActions.Open)),
      ComposeOver(new Padding(60, 0, 0, 152), Hint("Talk", ExampleActions.Talk)),
      Compose.Stack(ComposeStatus(), ComposeGoal()).Style(new Style { Padding = 14 }),
      Compose.Stack(Compose.Row(28, Hint("Map", ExampleActions.Map),
          Hint("Run", ExampleActions.Run), Hint("Crouch", ExampleActions.Crouch)).Style(ShowcaseTheme.Chip)
        .Align(Alignment.Bottom)).Style(new Style { Padding = 14 }));

  private static Element ComposeStatus()
    => Compose.Column(8, Compose.Progress(0.8f, ShowcaseTheme.CreateBar(0xE0685C)),
        Compose.Progress(0.55f, ShowcaseTheme.CreateBar(0x5CB8E0))).Width(220).Style(ShowcaseTheme.Chip)
      .Align(Alignment.TopLeft);

  private static Element ComposeGoal()
    => Compose.Column(4, Compose.Text("Find the lighthouse"), Compose.Text("240 m").Style(ShowcaseTheme.Caption))
      .Style(ShowcaseTheme.Chip).Align(Alignment.TopRight);

  /// <summary>Large, with the four directions as they are on the keyboard.</summary>
  private static Element ComposeTutorial()
    => ComposeScene("Tutorial", 0xE3C79A, 0xB98B5E, Compose.Row(56,
        ComposeLesson("Move", Compose.InputPrompt(ExampleActions.Move, PromptLayout.Spatial)),
        ComposeLesson("Jump", Compose.InputPrompt(ExampleActions.Jump)))
      .Style(ShowcaseTheme.Chip with { Padding = new Padding(36, 20) }).Align(Alignment.Center));

  /// <summary>Without anything behind, over a dark scene.</summary>
  private static Element ComposeAction()
    => ComposeScene("In action", 0x1B2036, 0x262B45, ComposeBox(0x3C4568, 120, 120, new Padding(0, 0, 0, 90),
        Alignment.Bottom), ComposeBox(0xF2F4F8, 4, 24, default, Alignment.Center),
      ComposeBox(0xF2F4F8, 24, 4, default, Alignment.Center),
      Compose.Stack(Compose.Text("12 / 30").Style(ShowcaseTheme.Title).Align(Alignment.BottomLeft)).Style(
        new Style { Padding = 20, TextColor = 0xF2F4F8 }),
      Compose.Stack(Compose.Column(12, Hint("Aim", ExampleActions.Aim),
        Hint("Throw", ExampleActions.Throw), Hint("Zoom", ExampleActions.Zoom)).Align(Alignment.BottomRight)).Style(
        new Style { Padding = 20, TextColor = 0xF2F4F8 }));

  /// <summary>Pages at the top, and what each button does at the bottom.</summary>
  private static Element ComposeMenu()
    => ComposeScene("Menu", 0x262B3A, 0x262B3A, Compose.Stack(
      Compose.Row(20, Compose.InputPrompt(ExampleActions.Previous).Align(Alignment.Center),
        Compose.Text("Sound").Style(ShowcaseTheme.Caption).Align(Alignment.Center),
        Compose.Text("Screen").Style(ShowcaseTheme.Title).Align(Alignment.Center),
        Compose.Text("Controls").Style(ShowcaseTheme.Caption).Align(Alignment.Center),
        Compose.InputPrompt(ExampleActions.Next).Align(Alignment.Center)).Align(Alignment.Top),
      Compose.Column(10, ComposeOption("Size", "1920 x 1080"), ComposeOption("Brightness", "80%"),
        ComposeOption("Quality", "High")).Width(520).Align(Alignment.Center),
      Compose.Row(28, Hint("Choose", ExampleActions.Confirm), Hint("Save", ExampleActions.Save),
        Hint("Back", ExampleActions.Back)).Align(Alignment.BottomRight)).Style(
      new Style { Padding = new Padding(24, 20), TextColor = 0xF2F4F8 }));

  private static Element Hint(string text, InputAction action)
    => Compose.InputHint(text, action);

  private static Element ComposeLesson(string text, Element prompt)
    => Compose.Column(12, prompt.Align(Alignment.Center),
      Compose.Text(text).Align(Alignment.Center)).Align(Alignment.Bottom);

  private static Element ComposeOption(string name, string value)
    => Compose.Row(Compose.Text(name), Compose.Spacer(),
      Compose.Text(value)).Style(new Style
      { Background = Fill.Color(0x323A50, 8), Padding = new Padding(16, 6) });

  private static Element ComposeOver(Padding padding, Element content)
    => Compose.Stack(content.Style(ShowcaseTheme.Chip with { Padding = new Padding(12, 6) })
      .Align(Alignment.Bottom)).Style(new Style { Padding = padding });

  private static Element ComposeBox(uint color, float width, float height, Padding padding, Alignment alignment)
    => Compose.Stack(Compose.Stack().Width(width).Height(height)
      .Style(new Style { Background = Fill.Color(color, 8) }).Align(alignment)).Style(new Style { Padding = padding });

  /// <summary>Sky and ground, with something over them, and the name of the example.</summary>
  private static Element ComposeScene(string name, uint sky, uint ground, params IEnumerable<Element> content)
    => Compose.Column(6, Compose.Text(name).Style(ShowcaseTheme.Caption),
      Compose.Stack([
        ComposeBox(ground, WIDTH, HEIGHT * 0.35f, default, Alignment.Bottom), .. content
      ]).Width(WIDTH).Height(HEIGHT).Style(new Style { Background = Fill.Color(sky, 8) }));
}
