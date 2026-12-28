// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Interface;

/// <summary>Row of a list.</summary>
/// <param name="Number">Tells it from the others, even from an equal shape.</param>
/// <param name="Shape">What it shows.</param>
public sealed record ShapeItem(int Number, Shape Shape);
