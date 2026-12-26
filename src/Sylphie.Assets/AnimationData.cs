// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Assets;

public sealed record AnimationData(string Name, float Seconds, IReadOnlyList<AnimationTrack> Tracks);
