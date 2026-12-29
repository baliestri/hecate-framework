// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;
using Sylphie.Audio;

namespace Prototype.Audio;

/// <summary>The sounds and the music of the showcase, and everything that it does with them.</summary>
public sealed class SoundBoard {
  /// <summary>How many sounds <see cref="PlayMany" /> asks for, which are more than fit.</summary>
  public const int MANY = 100;

  /// <summary>Meters from which the disc is not heard anymore.</summary>
  public const float REACH = 8;

  private const float FADE_SECONDS = 0.5f;

  /// <summary>Seconds from one music to the other.</summary>
  private const float CHANGE_SECONDS = 1.5f;

  /// <summary>Volume of each one of many sounds, which are only as loud as a single one when they are together.</summary>
  private const float MANY_VOLUME = 0.015f;

  private readonly SoundData _click;
  private readonly SoundData _humSound;
  private readonly Dictionary<Tune, MusicData> _music = [];
  private readonly Dictionary<Sample, SoundData> _sounds = [];
  private readonly List<Voice> _voices = [];
  private Voice? _hum;

  /// <summary>Loads the sounds and the music.</summary>
  /// <exception cref="AssetException">A file is missing or is not usable.</exception>
  public SoundBoard() {
    (Effects, Interface) = (Mixer.AddGroup(), Mixer.AddGroup());
    foreach (var sample in Enum.GetValues<Sample>()) _sounds.Add(sample, Load(sample.ToString()));

    foreach (var tune in Enum.GetValues<Tune>())
      _music.Add(tune, MusicLoader.Load(GetPath("music", $"{tune}.ogg")));

    (_click, _humSound) = (Load("click"), Load("hum"));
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

  /// <summary>Where the disc is.</summary>
  public Vector3 Disc {
    get;
    set
    {
      field = value;
      MoveSounds();
    }
  }

  /// <summary>Whether the effects come from the disc, instead of playing the same everywhere.</summary>
  public bool IsPlaced {
    get;
    set
    {
      field = value;
      MoveSounds();
    }
  }

  /// <summary>Whether the disc hums.</summary>
  public bool IsHumming => _hum is { IsPlaying: true };

  /// <summary>The music that was asked for, or null when there is none.</summary>
  public Tune? Tune { get; private set; }

  /// <summary>Changes to another music.</summary>
  public void PlayMusic(Tune tune) {
    Mixer.Music.Play(_music[tune], CHANGE_SECONDS);
    Tune = tune;
  }

  /// <summary>Fades the music.</summary>
  public void StopMusic() {
    Mixer.Music.Stop(CHANGE_SECONDS);
    Tune = null;
  }

  /// <summary>Starts the hum, or fades it.</summary>
  public void ToggleHum() {
    if (_hum is { IsPlaying: true } hum) {
      hum.Stop(FADE_SECONDS);
      _hum = null;
      return;
    }

    _hum = Mixer.Play(_humSound, Effects, new PlayOptions { Position = Disc, Radius = REACH, IsLooping = true });
    _voices.Add(_hum);
  }

  /// <summary>Plays a sound.</summary>
  public void Play(Sample sample)
    => PlayEffect(_sounds[sample], 1);

  /// <summary>Plays more sounds than fit, so that only some of them are heard.</summary>
  public void PlayMany() {
    for (var index = 0; index < MANY; index++)
      PlayEffect(_sounds[Sample.Bell], MANY_VOLUME);
  }

  /// <summary>Plays the click of a button.</summary>
  public void Click()
    => Mixer.Play(_click, Interface);

  /// <summary>Fades all the effects. The music goes on.</summary>
  public void Stop() {
    foreach (var voice in _voices) voice.Stop(FADE_SECONDS);

    _hum = null;
  }

  private void PlayEffect(SoundData sound, float volume)
    => _voices.Add(Mixer.Play(sound, Effects,
      new PlayOptions { Volume = volume, Position = IsPlaced ? Disc : null, Radius = REACH }));

  private void MoveSounds() {
    foreach (var voice in _voices) voice.Position = IsPlaced || voice == _hum ? Disc : null;
  }

  private static SoundData Load(string name)
    => SoundLoader.Load(GetPath("sounds", $"{name}.wav"));

  private static string GetPath(string directory, string name)
    => Path.Combine(AppContext.BaseDirectory, "Assets", directory, name.ToLowerInvariant());
}
