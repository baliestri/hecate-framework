// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Assets;

/// <summary>Animation of a model, with one track per node that moves.</summary>
/// <param name="Name">Name in the file.</param>
/// <param name="Seconds">Time of the last key.</param>
/// <param name="Tracks">Movement of each node.</param>
public sealed record AnimationData(string Name, float Seconds, IReadOnlyList<AnimationTrack> Tracks);
