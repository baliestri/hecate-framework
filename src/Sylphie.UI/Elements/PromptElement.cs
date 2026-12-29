// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;

namespace Sylphie.UI.Elements;

/// <summary>What to press for an action, with or without a text after it.</summary>
/// <remarks>Without anything to press, it takes no space and the elements beside it are placed as if it did not exist.</remarks>
internal sealed class PromptElement : LinearElement {
  private readonly PromptPartsElement _parts;

  internal PromptElement(InputAction action, InputDevice? device, Element? text = null,
    PromptLayout layout = PromptLayout.Inline) : this(new PromptPartsElement(action, device, layout), text) {
  }

  private PromptElement(PromptPartsElement parts, Element? text) : base(false, 0, [parts, text])
    => _parts = parts;

  internal override bool IsAbsent => _parts.IsEmpty;

  private protected override float Spacing => Screen!.Prompts.Settings!.Spacing;

  /// <summary>The element around also changes, because this one may appear or disappear.</summary>
  internal override void InvalidateItems() {
    base.InvalidateItems();
    Parent?.InvalidateItems();
  }

  /// <summary>The background of a key does not stop the pointer, which may be aiming at the game.</summary>
  private protected override Element? FindInside(Vector2 point)
    => null;

  internal override void Draw(Canvas canvas) {
    if (!IsAbsent) { base.Draw(canvas); }
  }
}
