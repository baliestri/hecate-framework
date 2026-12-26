// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.Assets;

/// <summary>Movement of one node. A value list is empty when the animation does not change it.</summary>
public sealed record AnimationTrack(
  int Node,
  IReadOnlyList<Keyframe<Vector3>> Translations,
  IReadOnlyList<Keyframe<Quaternion>> Rotations);
