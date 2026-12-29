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
}
