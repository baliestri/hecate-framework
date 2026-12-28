// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Input;

/// <summary>One of the buttons of an action.</summary>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct ActionSlot(InputAction Action, ButtonBinding Binding);
