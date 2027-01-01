// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Matches the <c>AirPatches</c> buffer of AirGrid.hlsl.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct AirPatchUniforms {
  /// <summary>Top and bottom of the air that is everywhere, its density, and the number of patches.</summary>
  internal Vector4 Base;

  internal Items Patches;

  internal static AirPatchUniforms Create(RenderFrame frame) {
    var result = new AirPatchUniforms();
    var count = 0;
    foreach (ref readonly var patch in frame.AirPatches)
      if (patch.IsEnabled) {
        result.Patches[count++] = new AirPatchData {
          Place = new Vector4(patch.Position, patch.Density), Scale = new Vector4(Vector3.One / patch.Radius, 0),
          Color = new Vector4(patch.Color, 0)
        };
      }

    var air = frame.Air;
    // Without a height, it has no density that could be divided by it.
    result.Base = air.IsEnabled ? new Vector4(air.Top, air.Bottom, air.Density, count) : new Vector4(1, 0, 0, count);
    return result;
  }

  [InlineArray(RenderFrame.MAXIMUM_AIR_PATCHES)]
  internal struct Items {
    private AirPatchData _first;
  }
}
