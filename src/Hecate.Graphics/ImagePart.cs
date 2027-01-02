// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Hecate.Graphics;

/// <summary>Rows that go from the memory to a texture of the GPU.</summary>
/// <param name="Image">Position of the image in the plan.</param>
/// <param name="Row">First row.</param>
/// <param name="Rows">Number of rows, which is 0 when the texture is only created.</param>
/// <param name="Start">Where the rows start among the bytes that are sent together.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct ImagePart(int Image, int Row, int Rows, int Start);
