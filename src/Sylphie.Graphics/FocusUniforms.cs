// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>A <see cref="DepthOfField" /> as Focus.hlsl reads it.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct FocusUniforms {
  /// <summary>Gives the meters from the focus to a point of the world, by a product with it.</summary>
  internal Vector4 Plane;

  /// <summary>Meters that are sharp to each side, and how much the blur grows for each meter.</summary>
  internal Vector4 Settings;

  internal static FocusUniforms Create(RenderFrame frame)
    => new() {
      Plane = new Vector4(-frame.View.M13, -frame.View.M23, -frame.View.M33,
        -frame.View.M43 - frame.DepthOfField.Distance),
      Settings = new Vector4(frame.DepthOfField.Range, frame.DepthOfField.Growth, 0, 0)
    };
}
