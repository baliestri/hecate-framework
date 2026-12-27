// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Interface;

/// <summary>Part of the interface that the showcase shows.</summary>
public enum Page {
  /// <summary>Buttons, choices, explanations, and a dialog.</summary>
  Controls,

  /// <summary>Ways to place elements, and a list that changes.</summary>
  Layout,

  /// <summary>A field, notes, and a text that appears little by little.</summary>
  Text,

  /// <summary>Pieces that the player carries from one place to another.</summary>
  Drag,

  /// <summary>What a game shows over itself while someone plays.</summary>
  Hud
}
