// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Sylphie.UI;

/// <summary>What an action of the game does while the player is at an element.</summary>
internal sealed record Shortcut(ButtonAction Action, Action Run);
