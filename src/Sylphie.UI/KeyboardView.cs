// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Core;
using Sylphie.UI.Elements;

namespace Sylphie.UI;

/// <summary>Virtual keyboard while it writes in a field.</summary>
internal sealed class KeyboardView {
  private const float SPACING = 6;

  private readonly VirtualKeyboard _keyboard;
  private readonly Signal<int> _page = new(0);

  internal KeyboardView(VirtualKeyboard keyboard, TextFieldElement field) {
    (_keyboard, Field) = (keyboard, field);
    Screen = new Screen(ComposeKeyboard);
  }

  internal TextFieldElement Field { get; }

  internal Screen Screen { get; }

  private Element ComposeKeyboard() {
    var keyboard = Compose.Column(SPACING * 2, new TextLineElement(Field.Editor).Style(_keyboard.Line),
        _keyboard.Pages.Count > 1 ? Compose.Row(SPACING, _keyboard.Pages.Select(ComposeButton)) : null,
        Compose.Column(_keyboard.Pages.Select((_, index) => Compose.When(() => _page.Value == index,
          () => ComposePage(index)))),
        _keyboard.Help is { } help ? Compose.Stack(help()).Align(Alignment.Top) : null)
      .Style(_keyboard.Panel).Align(Alignment.Bottom);
    return _keyboard.Transition is { } transition ? keyboard.Transition(transition) : keyboard;
  }

  private Element ComposeButton(KeyboardPage page, int index)
    => Compose.Button(page.Name, () => _page.Value = index).Height(_keyboard.KeySize).Grow().Style(_keyboard.Key)
      .Selected(Bind.OneWay(() => _page.Value == index));

  private Element ComposePage(int index)
    => Compose.Column(SPACING, _keyboard.Pages[index].Rows.Select((row, position) =>
      Compose.Row(SPACING, row.EnumerateRunes().Select((key, column) =>
        ComposeKey(key.ToString(), position == 0 && column == 0))).Align(Alignment.Top)));

  private Element ComposeKey(string key, bool isFirst) {
    var button = Compose.Button(key, () => Field.Insert(key)).Width(_keyboard.KeySize).Height(_keyboard.KeySize)
      .Style(_keyboard.Key);
    return isFirst ? button.InitialFocus() : button;
  }
}
