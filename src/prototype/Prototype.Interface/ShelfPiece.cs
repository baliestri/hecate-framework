// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Interface;

/// <summary>What the player carries.</summary>
/// <param name="Slot">Place where it was, which keeps it until it is dropped.</param>
/// <param name="Shape">What it is.</param>
public sealed record ShelfPiece(int Slot, Shape Shape);
