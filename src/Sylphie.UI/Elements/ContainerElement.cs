// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI.Elements;

/// <summary>Element with others inside.</summary>
internal abstract class ContainerElement : Element {
  private protected ContainerElement(IEnumerable<Element?> children) {
    ArgumentNullException.ThrowIfNull(children);
    Children = [.. children.OfType<Element>()];
  }

  private protected List<Element> Children { get; }

  internal override void InvalidateTree() {
    base.InvalidateTree();
    foreach (var child in Children) child.InvalidateTree();
  }

  private protected override void DrawContent(Canvas canvas) {
    foreach (var child in Children) child.Draw(canvas);
  }

  private protected override void AttachChildren(Screen screen) {
    foreach (var child in Children) child.Attach(screen, this);
  }

  private protected override void DetachChildren() {
    // A child that could not enter because it is somewhere else stays there.
    foreach (var child in Children)
      if (child.Parent == this) { child.Detach(); }
  }
}
