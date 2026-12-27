// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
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
      Help = "X deletes   Y space   LB/RB move   Start writes   B hides",
      KeySize = 60,
      Panel = ShowcaseTheme.Dialog,
      Transition = ShowcaseTheme.Rise,
      Line = ShowcaseTheme.Field,
      Key = ShowcaseTheme.Key
    };
}
