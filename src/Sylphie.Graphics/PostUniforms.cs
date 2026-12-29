// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Matches the <c>Post</c> buffer of Post.hlsl.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct PostUniforms {
  internal Matrix4x4 Projection;
  internal Matrix4x4 InverseProjection;
  internal Vector4 Texel;
  internal Vector4 Settings;

  /// <summary>What multiplies the colors.</summary>
  internal Vector4 Filter;

  /// <summary>Contrast and saturation, where one changes nothing.</summary>
  internal Vector4 Grading;

  /// <param name="frame">Frame with the effects.</param>
  /// <param name="projection">Projection with which the scene is drawn, which can differ from the one of the frame.</param>
  /// <exception cref="ArgumentException">The projection cannot be inverted.</exception>
  internal static PostUniforms Create(RenderFrame frame, in Matrix4x4 projection)
    => Matrix4x4.Invert(projection, out var inverse)
      ? new PostUniforms {
        Projection = projection, InverseProjection = inverse,
        Settings = new Vector4(frame.AmbientOcclusion.Radius, frame.AmbientOcclusion.Strength, frame.Bloom.Threshold,
          frame.Bloom.Strength),
        Filter = new Vector4(frame.ColorGrading.GetFilter(), 0),
        Grading = new Vector4(1 + frame.ColorGrading.Contrast, 1 + frame.ColorGrading.Saturation, 0, 0)
      }
      : throw new ArgumentException("The projection cannot be inverted.", nameof(projection));
}
