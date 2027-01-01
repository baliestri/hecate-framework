// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Interface;

/// <summary>Part of the interface that the showcase shows, in the order of the menu.</summary>
public enum Page {
  /// <summary>Ways to place elements, and a list that changes.</summary>
  Layout,

  /// <summary>A field, notes, and a text that appears little by little.</summary>
  Text,

  /// <summary>Corners, gradients, shadows, and glows.</summary>
  Surfaces,

  /// <summary>Buttons, choices, explanations, and a dialog.</summary>
  Buttons,

  /// <summary>Controls that have a value, each one by itself, and bars that show it.</summary>
  Values,

  /// <summary>Pieces that the player carries from one place to another.</summary>
  Drag,

  /// <summary>A screen of options made with those controls.</summary>
  Settings,

  /// <summary>What a game shows over itself while someone plays.</summary>
  Hud
}
