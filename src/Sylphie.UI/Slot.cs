// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>Place of an element that receives the value of a binding while the element is on a screen.</summary>
internal abstract class Slot(Element owner) {
  internal int Depth => owner.Depth;

  internal abstract bool IsEachFrame { get; }

  internal bool IsOpen { get; private protected set; }

  /// <summary>Reads the first value and starts to follow it.</summary>
  internal abstract void Open(Screen screen);

  /// <summary>Reads the value again and applies it if it is another one.</summary>
  internal abstract void Refresh();

  /// <summary>Makes the next refresh apply the value even if it is the same, because the element changed it.</summary>
  internal abstract void Forget();

  internal abstract void Close();
}
