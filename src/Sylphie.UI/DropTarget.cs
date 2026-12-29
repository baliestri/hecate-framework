// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>What an element does with a value that a player drops on it.</summary>
/// <param name="Accepts">Whether the value may be dropped here.</param>
/// <param name="Drop">Receives an accepted value.</param>
internal sealed record DropTarget(Func<object, bool> Accepts, Action<object> Drop);
