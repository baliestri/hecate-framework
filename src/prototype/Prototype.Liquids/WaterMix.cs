// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Hecate.Core;
using Hecate.Graphics;

namespace Prototype.Liquids;

/// <summary>Water of the pond and of the river, whose values the player changes one at a time.</summary>
public sealed class WaterMix {
  private readonly static Value[] _values = [
    OfWater("Clarity", " m", 0.05f, 3, water => water.Clarity, (water, amount) => water with { Clarity = amount }),
    OfWater("Foam", " m", 0.02f, 0.6f, water => water.Foam, (water, amount) => water with { Foam = amount }),
    OfWater("Foam roughness", "", 0.1f, 1, water => water.FoamRoughness,
      (water, amount) => water with { FoamRoughness = amount }),
    OfWater("Crests", "", 0.05f, 1, water => water.Crests, (water, amount) => water with { Crests = amount }),
    OfWater("Ripples", "", 0.1f, 1, water => water.Ripples, (water, amount) => water with { Ripples = amount }),
    OfWater("Shine", "", 0.25f, 4, water => water.Shine, (water, amount) => water with { Shine = amount }),
    OfWater("Pixels per meter", "", 4, 40, water => water.PixelsPerMeter,
      (water, amount) => water with { PixelsPerMeter = amount }),
    new("River speed", " m/s", 0.25f, 4, mix => mix.Speed, (mix, amount) => mix.Speed = amount)
  ];

  private int _chosen;

  /// <summary>Starts with a water.</summary>
  /// <param name="water">How it looks.</param>
  /// <param name="speed">Meters per second of the river.</param>
  public WaterMix(in Liquid water, float speed) {
    (Water, Speed) = (water, speed);
    Lines = Describe();
  }

  /// <summary>Number of values that can be changed.</summary>
  public static int Count => _values.Length;

  /// <summary>The water with the values of now.</summary>
  public Liquid Water { get; private set; }

  /// <summary>Meters per second of the river.</summary>
  public float Speed { get; private set; }

  /// <summary>A line about each value, with a mark at the one that changes.</summary>
  public IReadOnlyList<string> Lines { get; private set; }

  /// <summary>Returns the water of a look.</summary>
  public static Liquid Create(LiquidLook look) {
    var water = new Liquid(LinearColor.FromRgb(0x1B8A86)) { Clarity = 0.55f, Shine = 1 };
    return look switch {
      LiquidLook.Calm => water with { Foam = 0.06f, FoamRoughness = 0.2f, Ripples = 0.2f },
      LiquidLook.Windy => water with { Foam = 0.12f, FoamRoughness = 0.8f, Crests = 0.45f, Ripples = 0.6f },
      var _ => water with { Foam = 0.3f, FoamRoughness = 1, Crests = 1, Ripples = 1 }
    };
  }

  /// <summary>Takes every value from a look.</summary>
  public void Show(LiquidLook look) {
    Water = Create(look);
    Lines = Describe();
  }

  /// <summary>Goes to another value, and around the ends.</summary>
  /// <param name="step">How many to go forward, or back when it is negative.</param>
  public void Choose(int step) {
    _chosen = ((_chosen + step) % _values.Length + _values.Length) % _values.Length;
    Lines = Describe();
  }

  /// <summary>Changes the chosen value by one step, up when the direction is positive.</summary>
  public void Change(int direction) {
    var value = _values[_chosen];
    // In whole steps, so that the numbers do not get digits that nobody chose.
    var amount = MathF.Round((value.Get(this) + direction * value.Step) / value.Step) * value.Step;
    value.Set(this, MathF.Round(Math.Clamp(amount, 0, value.Greatest), 2));
    Lines = Describe();
  }

  private static Value OfWater(string name, string unit, float step, float greatest, Func<Liquid, float> get,
    Func<Liquid, float, Liquid> set)
    => new(name, unit, step, greatest, mix => get(mix.Water), (mix, amount) => mix.Water = set(mix.Water, amount));

  private string[] Describe()
    => [
      .. _values.Select((value, index)
        => string.Create(CultureInfo.InvariantCulture,
          $"{(index == _chosen ? '>' : ' ')} {value.Name}: {value.Get(this):0.##}{value.Unit}"))
    ];

  /// <summary>Something that the player can change.</summary>
  /// <param name="Name">How the panel calls it.</param>
  /// <param name="Unit">What comes after the number.</param>
  /// <param name="Step">How much each press changes it.</param>
  /// <param name="Greatest">Where it stops.</param>
  /// <param name="Get">Reads it.</param>
  /// <param name="Set">Changes it.</param>
  private sealed record Value(
    string Name,
    string Unit,
    float Step,
    float Greatest,
    Func<WaterMix, float> Get,
    Action<WaterMix, float> Set
  );
}
