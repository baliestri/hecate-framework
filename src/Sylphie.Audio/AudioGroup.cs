// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Audio;

/// <summary>Sounds whose volume changes together, such as the ones of the interface.</summary>
public sealed class AudioGroup {
  private volatile float _volume = 1;

  internal AudioGroup(AudioMixer mixer)
    => Mixer = mixer;

  internal AudioMixer Mixer { get; }

  /// <summary>Volume of every sound of the group, from 0 to 1.</summary>
  public float Volume { get => _volume; set => _volume = Audio.Volume.Check(value); }
}
