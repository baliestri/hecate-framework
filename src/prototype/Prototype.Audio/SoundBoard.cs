// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;
using Sylphie.Audio;

namespace Prototype.Audio;

/// <summary>The sounds of the showcase, and everything that it does with them.</summary>
public sealed class SoundBoard {
  /// <summary>How many sounds <see cref="PlayMany" /> asks for, which are more than fit.</summary>
  public const int MANY = 100;

  private const float FADE_SECONDS = 0.5f;

  /// <summary>Volume of each one of many sounds, which are only as loud as a single one when they are together.</summary>
  private const float MANY_VOLUME = 0.015f;

  private readonly SoundData _click;
  private readonly Dictionary<Sample, SoundData> _sounds = [];
  private readonly List<Voice> _voices = [];

  /// <summary>Loads the sounds.</summary>
  /// <exception cref="AssetException">A sound is missing or is not usable.</exception>
  public SoundBoard() {
    (Effects, Interface) = (Mixer.AddGroup(), Mixer.AddGroup());
    foreach (var sample in Enum.GetValues<Sample>()) _sounds.Add(sample, Load(sample.ToString()));

    _click = Load("click");
  }

  /// <summary>Mixes everything.</summary>
  public AudioMixer Mixer { get; } = new();

  /// <summary>Group of the sounds that the player chooses.</summary>
  public AudioGroup Effects { get; }

  /// <summary>Group of the clicks of the buttons.</summary>
  public AudioGroup Interface { get; }

  /// <summary>How many effects are playing.</summary>
  public int Playing {
    get
    {
      _voices.RemoveAll(static voice => !voice.IsPlaying);
      return _voices.Count;
    }
  }

  /// <summary>Plays a sound.</summary>
  public void Play(Sample sample)
    => _voices.Add(Mixer.Play(_sounds[sample], Effects));

  /// <summary>Plays more sounds than fit, so that only some of them are heard.</summary>
  public void PlayMany() {
    for (var index = 0; index < MANY; index++)
      _voices.Add(Mixer.Play(_sounds[Sample.Bell], Effects, new PlayOptions { Volume = MANY_VOLUME }));
  }

  /// <summary>Plays the click of a button.</summary>
  public void Click()
    => Mixer.Play(_click, Interface);

  /// <summary>Fades all the effects.</summary>
  public void Stop() {
    foreach (var voice in _voices) voice.Stop(FADE_SECONDS);
  }

  private static SoundData Load(string name)
    => SoundLoader.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "sounds", $"{name.ToLowerInvariant()}.wav"));
}
