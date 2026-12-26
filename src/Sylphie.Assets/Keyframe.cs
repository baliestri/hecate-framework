// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Assets;

[StructLayout(LayoutKind.Auto)]
public readonly record struct Keyframe<T>(float Seconds, T Value) where T : struct;
