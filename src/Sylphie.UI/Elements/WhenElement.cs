// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI.Elements;

/// <summary>Content that exists while a condition is true.</summary>
internal sealed class WhenElement : FragmentElement {
  internal WhenElement(Binding<bool> condition, Func<Element> content)
    => AddSlot(condition, value => Replace(value ? [content()] : []));
}
