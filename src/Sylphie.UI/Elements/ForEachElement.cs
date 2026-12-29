// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI.Elements;

/// <summary>One element for each item of a list.</summary>
internal sealed class ForEachElement<TItem, TKey> : FragmentElement where TKey : notnull {
  private readonly Func<TItem, TKey> _key;
  private readonly Func<TItem, Element> _template;
  private Dictionary<TKey, (TItem Item, Element Element)> _elements = [];

  internal ForEachElement(Binding<IEnumerable<TItem>> items, Func<TItem, TKey> key, Func<TItem, Element> template) {
    (_key, _template) = (key, template);
    // The copy is made inside the binding, which reads the signals of the list.
    AddSlot(new Binding<TItem[]>(items.Kind, () => [.. items.Read()]), Update);
  }

  private protected override void DetachChildren() {
    base.DetachChildren();
    _elements.Clear();
  }

  private void Update(TItem[] items) {
    var elements = new Dictionary<TKey, (TItem Item, Element Element)>(items.Length);
    var children = new List<Element>(items.Length);
    foreach (var item in items) {
      var key = _key(item);
      var element = _elements.TryGetValue(key, out var previous) &&
                    EqualityComparer<TItem>.Default.Equals(previous.Item, item)
        ? previous.Element
        : _template(item);
      if (!elements.TryAdd(key, (item, element))) {
        throw new InvalidOperationException($"Two items have the key '{key}'.");
      }

      children.Add(element);
    }

    _elements = elements;
    Replace(children);
  }
}
