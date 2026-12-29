// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>What the left and right directions do at a control that has a value.</summary>
public enum ValueNavigation {
  /// <summary>They change the value. The other directions take the focus to another control.</summary>
  Direct,

  /// <summary>
  ///   They move the focus, like the others, until the player confirms. From then on they change the value, until the
  ///   player confirms again or goes back. It suits controls that are beside others.
  /// </summary>
  OnConfirm
}
