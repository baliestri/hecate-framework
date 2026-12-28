// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI.Elements;

/// <summary>Content that the player can press.</summary>
internal sealed class ButtonElement(Element content, Action onClick) : StackElement([content]) {
  internal override bool IsControl => true;

  internal override Action Action => onClick;
}
