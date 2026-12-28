// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Interface;

/// <summary>Something that the player wrote.</summary>
/// <param name="Number">Tells it from the others, even from an equal text.</param>
/// <param name="Text">What was written.</param>
public sealed record Note(int Number, string Text);
