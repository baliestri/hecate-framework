// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.UI;

namespace Prototype.Interface;

/// <summary>Question over everything else, for what cannot be undone.</summary>
public sealed class ConfirmDialog {
  private readonly string _answer;
  private readonly string _question;
  private readonly Action _run;
  private readonly Screen _screen;
  private readonly ScreenStack _screens;

  private ConfirmDialog(ScreenStack screens, string question, string answer, Action run) {
    (_screens, _question, _answer, _run) = (screens, question, answer, run);
    _screen = new Screen(ComposeQuestion) { IsModal = true };
  }

  /// <summary>Opens the question. Going back is the same as cancelling, which has the focus.</summary>
  /// <param name="screens">Screens of the showcase.</param>
  /// <param name="question">What to ask.</param>
  /// <param name="answer">Name of the button that agrees.</param>
  /// <param name="run">Runs when the player agrees, after the dialog closes.</param>
  public static void Open(ScreenStack screens, string question, string answer, Action run) {
    ArgumentNullException.ThrowIfNull(screens);
    screens.Open(new ConfirmDialog(screens, question, answer, run)._screen);
  }

  private Element ComposeQuestion()
    => Compose.Stack(Compose.Column(20, Compose.Text(_question),
          Compose.Row(12, Compose.Button("Cancel", Close).Style(ShowcaseTheme.Button),
            Compose.Button(_answer, Agree).Style(ShowcaseTheme.Button))).Style(ShowcaseTheme.Dialog)
        .Align(Alignment.Center).Transition(ShowcaseTheme.Pop)).Style(ShowcaseTheme.Veil)
      .Transition(ShowcaseTheme.Fade);

  private void Close()
    => _screens.Close(_screen);

  private void Agree() {
    Close();
    _run();
  }
}
