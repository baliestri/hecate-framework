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

  /// <exception cref="ArgumentException">The projection of the frame cannot be inverted.</exception>
  internal static PostUniforms Create(RenderFrame frame)
    => Matrix4x4.Invert(frame.Projection, out var inverse)
      ? new PostUniforms {
        Projection = frame.Projection, InverseProjection = inverse,
        Settings = new Vector4(frame.AmbientOcclusion.Radius, frame.AmbientOcclusion.Strength, frame.Bloom.Threshold,
          frame.Bloom.Strength)
      }
      : throw new ArgumentException("The projection cannot be inverted.", nameof(frame));
}
