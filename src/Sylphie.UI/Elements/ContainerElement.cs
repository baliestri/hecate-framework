// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Element with others inside.</summary>
internal abstract class ContainerElement : Element {
  private bool _hasItems;

  private protected ContainerElement(IEnumerable<Element?> children) {
    ArgumentNullException.ThrowIfNull(children);
    Children = [.. children.OfType<Element>()];
  }

  private protected List<Element> Children { get; }

  /// <summary>Children to place, with the content of <see cref="FragmentElement" /> instead of the fragment.</summary>
  private protected List<Element> Items {
    get
    {
      if (_hasItems) { return field; }

      field.Clear();
      Collect(field);
      _hasItems = true;
      return field;
    }
  } = [];

  internal override void InvalidateItems() {
    _hasItems = false;
    InvalidateMeasure();
  }

  internal override void InvalidateTree() {
    base.InvalidateTree();
    foreach (var child in Children) child.InvalidateTree();
  }

  internal override float StartLeaving() {
    var seconds = base.StartLeaving();
    foreach (var child in Children)
      seconds = MathF.Max(seconds, child.IsLeaving ? child.LeavingSeconds : child.StartLeaving());

    return seconds;
  }

  internal override void CollectControls(List<Element> controls) {
    base.CollectControls(controls);
    foreach (var item in Items) item.CollectControls(controls);
  }

  internal override void UpdateEnabled() {
    base.UpdateEnabled();
    foreach (var child in Children)
      if (child.Parent == this) { child.UpdateEnabled(); }
  }

  private protected override Element? FindInside(Vector2 point) {
    for (var index = Items.Count - 1; index >= 0; index--)
      if (Items[index].Find(point) is { } element) { return element; }

    return null;
  }

  private protected void Collect(List<Element> items) {
    foreach (var child in Children)
      if (child.IsLeaving ||
          child.IsAbsent) { }
      else if (child is FragmentElement fragment) { fragment.Collect(items); }
      else { items.Add(child); }
  }

  /// <summary>Also draws what is leaving, which has no place among the others anymore.</summary>
  private protected override void DrawContent(Canvas canvas) {
    foreach (var child in Children) child.Draw(canvas);
  }

  private protected override void AttachChildren(Screen screen) {
    _hasItems = false;
    foreach (var child in Children) child.Attach(screen, this);
  }

  private protected override void DetachChildren() {
    // A child that could not enter because it is somewhere else stays there.
    foreach (var child in Children)
      if (child.Parent == this) { child.Detach(); }
  }
}
