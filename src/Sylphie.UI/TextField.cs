// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Input;

namespace Sylphie.UI;

/// <summary>Single line of text that the player edits.</summary>
/// <param name="maximumLength">Largest length of <see cref="Text" />.</param>
public sealed class TextField(int maximumLength) {
  private readonly LineEditor _editor = new(maximumLength);

  /// <summary>What was written so far.</summary>
  public string Text => _editor.Text;

  /// <summary>Index in <see cref="Text" /> where typed characters enter.</summary>
  public int Caret => _editor.Caret;

  /// <summary>Removes all the text.</summary>
  public void Clear()
    => _editor.Set("");

  /// <summary>Handles the typed text and the editing keys of a frame.</summary>
  public void Update(InputState input) {
    ArgumentNullException.ThrowIfNull(input);
    _editor.Update(input);
  }

  /// <summary>Draws the part of the text around the caret that fits in the area.</summary>
  public void Draw(Canvas canvas, RectangleF area, Vector4 color) {
    ArgumentNullException.ThrowIfNull(canvas);
    _editor.Draw(canvas, canvas.Font, area, color, 1, true);
  }
}
