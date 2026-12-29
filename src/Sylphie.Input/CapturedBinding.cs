// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;

namespace Sylphie.Input;

/// <summary>What the player chose for an action. It changes nothing until the game binds it.</summary>
/// <param name="Action">Action that was waiting.</param>
/// <param name="Binding">What the player pressed.</param>
/// <param name="Conflict">Another action of the same map that uses it, or null. Binding takes it from a button action.</param>
[SuppressMessage("ReSharper", "NotAccessedPositionalProperty.Global",
  Justification = "Public for the game, which warns the player about the conflict.")]
public sealed record CapturedBinding(ButtonAction Action, ButtonBinding Binding, InputAction? Conflict);
