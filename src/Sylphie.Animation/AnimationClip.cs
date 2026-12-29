// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;

namespace Sylphie.Animation;

/// <summary>Looping animation that can be sampled at any time.</summary>
/// <param name="data">Movement read from a model.</param>
public sealed class AnimationClip(AnimationData data) {
  /// <summary>Name in the file.</summary>
  public string Name => data.Name;

  /// <summary>How long one repetition lasts.</summary>
  public float Seconds => data.Seconds;

  /// <summary>Overwrites the poses of the joints this clip moves.</summary>
  public void Sample(float seconds, Span<JointPose> poses) {
    var time = data.Seconds > 0 ? seconds % data.Seconds : 0;
    foreach (var track in data.Tracks) {
      ref var pose = ref poses[track.Node];
      pose = new JointPose(
        Interpolate(track.Translations, time, pose.Translation, Vector3.Lerp),
        Interpolate(track.Rotations, time, pose.Rotation, Quaternion.Slerp));
    }
  }

  private static T Interpolate<T>(IReadOnlyList<Keyframe<T>> keys, float time, T fallback, Func<T, T, float, T> blend)
    where T : struct {
    if (keys.Count == 0) { return fallback; }

    if (time <= keys[0].Seconds) { return keys[0].Value; }

    for (var index = 1; index < keys.Count; index++) {
      var (next, value) = keys[index];
      if (time > next) { continue; }

      var (previous, start) = keys[index - 1];
      return blend(start, value, (time - previous) / (next - previous));
    }

    return keys[^1].Value;
  }
}
