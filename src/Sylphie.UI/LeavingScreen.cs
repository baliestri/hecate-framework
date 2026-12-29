// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.UI;

/// <summary>Elements of a closed screen that are still drawn.</summary>
/// <param name="Root">Element with all the others.</param>
/// <param name="Below">Open screen right below them, or null.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct LeavingScreen(Element Root, Screen? Below);
