// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Group whose children are placed by the element outside, as if they were directly in it.</summary>
internal abstract class FragmentElement() : ContainerElement([]) {
  internal override void InvalidateItems()
    => Parent?.InvalidateItems();

  /// <summary>Removes what finished leaving.</summary>
  internal void Forget(Element child)
    => Children.Remove(child);

  /// <summary>Changes the children, keeping on the screen the ones that are in both lists.</summary>
  private protected void Replace(List<Element> children) {
    foreach (var child in Children)
      // The same element may come back before it leaves.
      if (child.IsLeaving == children.Contains(child) &&
          (child.IsLeaving || !child.TryLeave())) { child.Detach(); }

    KeepLeaving(children);
    Children.Clear();
    Children.AddRange(children);
    InvalidateItems();
    foreach (var child in children)
      if (child.Parent != this) { child.Attach(Screen!, this); }
  }

  /// <summary>Adds the children that are leaving to the next ones, after the ones that they were in front of.</summary>
  private void KeepLeaving(List<Element> children) {
    var index = 0;
    foreach (var child in Children)
      if (child.IsLeaving) { children.Insert(index++, child); }
      else if (children.IndexOf(child) is >= 0 and var kept) { index = kept + 1; }
  }

  private protected override Vector2 MeasureContent(float width)
    => Vector2.Zero;

  /// <summary>The bindings already added the children.</summary>
  private protected override void AttachChildren(Screen screen) { }

  private protected override void DetachChildren() {
    base.DetachChildren();
    Children.Clear();
  }

  private protected override void VerifyEditable()
    => throw new InvalidOperationException("Set this on the content, because the group itself has no place.");
}
