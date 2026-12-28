// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Prototype.Input;

/// <summary>Commands that appear together in the <see cref="PromptGallery" />.</summary>
/// <param name="Name">Name of the group.</param>
/// <param name="Device">Device whose bindings to show.</param>
/// <param name="Rows">Actions, in the lines where they fit.</param>
public sealed record PromptGroup(string Name, InputDevice Device, IReadOnlyList<IReadOnlyList<InputAction>> Rows);
