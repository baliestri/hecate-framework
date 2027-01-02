// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Hecate.Graphics;

/// <summary>What an image takes, whatever its format is.</summary>
/// <param name="RowSize">Bytes of each row.</param>
/// <param name="Rows">Number of rows.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct ImageRows(int RowSize, int Rows) {
  internal long Size => (long)RowSize * Rows;
}
