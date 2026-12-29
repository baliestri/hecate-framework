// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>What an element gives to a player who drags it.</summary>
/// <param name="Read">Returns the value, or null when there is nothing to take.</param>
/// <param name="Compose">Creates what follows the player.</param>
internal sealed record DragSource(Func<object?> Read, Func<object, Element> Compose);
