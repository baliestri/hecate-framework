// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.UI;

namespace Prototype.Interface;

/// <summary>Keyboard on the screen, for who writes with a controller.</summary>
public static class ShowcaseKeyboard {
  /// <summary>Creates the keyboard.</summary>
  public static VirtualKeyboard Create()
    => new() {
      Pages = [
        new KeyboardPage("abc", "1234567890", "qwertyuiop", "asdfghjkl'", "zxcvbnm,.?"),
        new KeyboardPage("ABC", "1234567890", "QWERTYUIOP", "ASDFGHJKL\"", "ZXCVBNM;:!"),
        new KeyboardPage("áé", "áàâãéêíóôõ", "úüçÁÀÂÃÉÊÍ", "ÓÔÕÚÜÇ")
      ],
      Help = ComposeHelp,
      KeySize = 60,
      Panel = ShowcaseTheme.Dialog,
      Transition = ShowcaseTheme.Rise,
      Line = ShowcaseTheme.Field,
      Key = ShowcaseTheme.Key
    };

  /// <summary>Shows the buttons of the keyboard, with the symbols of the controller in use.</summary>
  private static Element ComposeHelp()
    => Compose.Row(18, Compose.InputHint("deletes", InterfaceActions.Delete),
      Compose.InputHint("space", InterfaceActions.Space),
      Compose.Row(6, Compose.InputPrompt(InterfaceActions.CaretBack),
        Compose.InputHint("move", InterfaceActions.CaretForward)),
      Compose.InputHint("writes", InterfaceActions.Submit), Compose.InputHint("hides", InterfaceActions.Back));
}
