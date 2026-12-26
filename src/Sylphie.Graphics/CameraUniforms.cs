// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Matches the <c>Camera</c> buffer of Scene.hlsl.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct CameraUniforms {
  internal Matrix4x4 ViewProjection;
  internal Matrix4x4 LightViewProjection;
}
