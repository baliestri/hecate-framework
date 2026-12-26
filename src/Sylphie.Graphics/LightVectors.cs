// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.CompilerServices;

namespace Sylphie.Graphics;

[InlineArray(RenderFrame.MAXIMUM_LIGHTS)]
internal struct LightVectors {
  private Vector4 _first;
}
