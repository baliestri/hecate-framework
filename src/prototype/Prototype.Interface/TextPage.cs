// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Sylphie.Core;
using Sylphie.UI;

namespace Prototype.Interface;

/// <summary>
///   Text over many colors, with other colors and pictures, and appearing little by little, and a field that writes notes.
/// </summary>
public sealed class TextPage {
  /// <summary>Longest note, in characters.</summary>
  public const int MAXIMUM = 40;

  private const float SPEED = 40;

  private readonly static string[] _speeches = [
    "Press this to read something else, one character after another.",
    "The text takes its whole space from the start, so nothing around it moves while it appears.",
    "A different text starts again, even when the previous one did not end."
  ];

  private readonly Signal<string> _draft = new("");
  private readonly SignalList<Note> _notes = [];
  private readonly Signal<int> _speech = new(0);
  private int _lastNumber;

  /// <summary>Notes, from the newest to the oldest.</summary>
  public IReadOnlyList<Note> Notes => _notes;

  /// <summary>What is in the field.</summary>
  public string Draft => _draft.Value;

  /// <summary>Text that appears little by little.</summary>
  public string Speech => _speeches[_speech.Value];

  /// <summary>Composes the page.</summary>
  public Element ComposePage()
    => Compose.Column(16, Compose.Text("Text").Style(ShowcaseTheme.Title),
      Compose.Button(Compose.Text(Bind.OneWay(() => Speech)).Reveal(SPEED),
        () => _speech.Value = (_speech.Value + 1) % _speeches.Length).Style(ShowcaseTheme.Button),
      Compose.Text("Write a note, and press it to remove it. A controller brings its own keyboard")
        .Style(ShowcaseTheme.Caption),
      Compose.Row(12, Compose.TextField(Bind.TwoWay(_draft), MAXIMUM, Write).Style(ShowcaseTheme.Field).Grow(),
        Compose.Text(Bind.OneWay(() => string.Create(CultureInfo.InvariantCulture, $"{Draft.Length}/{MAXIMUM}")))
          .Style(ShowcaseTheme.Caption).Width(70).Align(Alignment.Left)),
      Compose.Scroll(Compose.Column(8, Compose.ForEach(() => Notes, note => note.Number, ComposeNote)),
        ShowcaseTheme.Scroll).Grow(),
      Compose.RichText(Bind.OneWay(DescribeNotes)),
      Stripes.PutBehind(Compose.Row(40, Compose.Text("Plain").Style(ShowcaseTheme.OverStripes),
          Compose.Text("Copy").Style(ShowcaseTheme.Lifted), Compose.Text("Shadow").Style(ShowcaseTheme.Shaded),
          Compose.Text("Outline").Style(ShowcaseTheme.Outlined), Compose.Text("Glow").Style(ShowcaseTheme.Glowing))
        .Style(ShowcaseTheme.Well with { Background = null }).Align(Alignment.Center), 24));

  /// <summary>Says how many notes there are, with a picture and a color in the middle of the sentence.</summary>
  private TextRun[] DescribeNotes()
    => [
      "Each note is worth a ", ShapePictures.Get(Shape.Star), ", so you have ",
      new(Notes.Count.ToString(CultureInfo.InvariantCulture)) { Color = 0xF0C460 },
      ShapePictures.Get(Shape.Star), ". A ", new("color") { Color = 0x7FE09A }, " or a ",
      ShapePictures.Get(Shape.Hexagon), " may be anywhere in a sentence"
    ];

  private Element ComposeNote(Note note)
    => Compose.Button(Compose.Text(note.Text), () => _notes.Remove(note)).Style(ShowcaseTheme.Button)
      .Move(ShowcaseTheme.Rearrange).Transition(ShowcaseTheme.Fade);

  private void Write() {
    var text = Draft.Trim();
    if (text.Length == 0) { return; }

    _notes.Insert(0, new Note(++_lastNumber, text));
    _draft.Value = "";
  }
}
