// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;

namespace Sylphie.UI.Elements;

/// <summary>Text whose characters may appear one after another.</summary>
internal abstract class RevealElement : Element {
  private int _count;
  private float _elapsed;
  private bool _isRevealing;
  private float? _speed;

  /// <summary>How many characters already appeared.</summary>
  [SuppressMessage("ReSharper", "PossibleInvalidOperationException", Justification = "Only who has a speed reveals.")]
  private protected int Revealed => _isRevealing ? (int)(_elapsed * _speed!.Value) : int.MaxValue;

  private protected override void SetRevealSpeed(float speed)
    => _speed = speed;

  private protected override bool AdvanceMotion(float seconds) {
    _elapsed += seconds;
    _isRevealing = _isRevealing && _elapsed * _speed < _count;
    return base.AdvanceMotion(seconds) || _isRevealing;
  }

  private protected abstract int CountCharacters();

  /// <summary>A new text starts again from nothing.</summary>
  private protected void StartRevealing() {
    _isRevealing = _speed is not null && Screen is { IsAnimated: true };
    if (!_isRevealing) { return; }

    (_elapsed, _count) = (0, CountCharacters());
    Screen!.Clock.Move(this);
  }

  /// <summary>Returns the beginning of a text, and how many characters are left for what comes after it.</summary>
  private protected static ReadOnlySpan<char> Take(ReadOnlySpan<char> text, ref int left) {
    var length = 0;
    foreach (var character in text.EnumerateRunes()) {
      if (left == 0) { break; }

      left--;
      length += character.Utf16SequenceLength;
    }

    return text[..length];
  }
}
