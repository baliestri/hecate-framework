// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Matches <c>AirPatch</c> of AirGrid.hlsl.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct AirPatchData {
  /// <summary>Center, and the density there in W.</summary>
  internal Vector4 Place;

  /// <summary>One divided by each radius.</summary>
  internal Vector4 Scale;

  internal Vector4 Color;
}
