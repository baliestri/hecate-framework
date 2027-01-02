// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Hecate.Graphics;

/// <summary>Something transparent to draw: an instance of a mesh, or billboards that are neighbors in the order.</summary>
/// <param name="Mesh">Mesh of the instance, or null for billboards.</param>
/// <param name="Image">Image of the billboards, or null when they have only a color.</param>
/// <param name="First">Place of the first one, among the instances or among the billboards.</param>
/// <param name="Count">How many there are, which is one for an instance.</param>
/// <param name="IsCard">Whether the billboards are cards, which have a place among the cards.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct TransparentRange(
  MeshId? Mesh,
  ImageId? Image,
  uint First,
  uint Count,
  bool IsCard = false
);
