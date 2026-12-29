// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Interface;

/// <summary>Something that just happened.</summary>
/// <param name="Number">Tells it from the others, even from an equal text.</param>
/// <param name="Text">What to say about it.</param>
/// <param name="End">When it disappears, in seconds of the state.</param>
public sealed record Notice(int Number, string Text, float End);
