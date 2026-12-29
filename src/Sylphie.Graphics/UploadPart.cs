// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Bytes that go from the memory to a buffer of the GPU.</summary>
/// <param name="Buffer">Position of the buffer in the plan.</param>
/// <param name="Offset">Where the bytes start, in the buffer.</param>
/// <param name="Length">Number of bytes.</param>
/// <param name="Start">Where the bytes start among the ones that are sent together.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct UploadPart(int Buffer, int Offset, int Length, int Start);
