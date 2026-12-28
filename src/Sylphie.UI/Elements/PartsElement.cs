// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Element made of parts, which have their own styles and follow its states.</summary>
internal abstract class PartsElement(params IEnumerable<Element> parts) : ContainerElement(parts) {
  private bool _hasParts;

  internal override void SetState(ElementStates state, bool isActive) {
    base.SetState(state, isActive);
    ShareState(state, isActive);
  }

  /// <summary>Gives the parts the styles and the sizes of the look.</summary>
  private protected abstract void ApplyLook();

  /// <summary>Returns the states that a part takes from the element.</summary>
  private protected virtual ElementStates GetShared(Element part, ElementStates states)
    => states;

  /// <summary>Uses another look, now or when the parts enter the screen.</summary>
  private protected void RefreshLook() {
    if (!_hasParts) { return; }

    ApplyLook();
    InvalidateMeasure();
  }

  private protected override void AttachChildren(Screen screen) {
    base.AttachChildren(screen);
    // The state and the look of the element came before its parts were there to receive them.
    _hasParts = true;
    ShareState(States, true);
    ApplyLook();
  }

  private protected override void DetachChildren() {
    _hasParts = false;
    base.DetachChildren();
  }

  private protected override Vector2 MeasureContent(float width) {
    foreach (var part in Children) part.Measure(width);

    return Vector2.Zero;
  }

  /// <summary>Returns a space with a size at the center of another one.</summary>
  private protected static RectangleF Center(RectangleF area, Vector2 size)
    => new(area.X + (area.Width - size.X) / 2, area.Y + (area.Height - size.Y) / 2, size.X, size.Y);

  private void ShareState(ElementStates states, bool isActive) {
    // Whether each part is enabled comes from the elements around it.
    states &= ~ElementStates.Disabled;
    foreach (var part in Children) part.SetState(GetShared(part, states), isActive);
  }
}
