// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Graphics;

namespace Prototype.Effects.Tests;

public sealed class TableCycleTests {
  private readonly static ColorTableId _dusk = new(1);
  private readonly static ColorTableId _faded = new(2);
  private readonly static (string, ColorTableId)[] _tables = [("dusk", _dusk), ("faded", _faded)];

  [Fact]
  public void StartsWithoutATable() {
    var cycle = new TableCycle(_tables);
    cycle.Update(10);
    Assert.Equal(ColorLookup.Disabled, cycle.GetLookup());
    Assert.Empty(cycle.Describe());
  }

  [Fact]
  public void GoesThroughEveryTableAndBackToNone() {
    var cycle = new TableCycle(_tables);
    Assert.Equal(new ColorLookup(_dusk, 0.5f), Halfway());
    Assert.Equal(["Colors: none to dusk, 50%"], cycle.Describe());
    Assert.Equal(new ColorLookup(_dusk), End());
    Assert.Equal(["Colors: dusk"], cycle.Describe());
    Assert.Equal(new ColorLookup(_dusk) { Next = _faded, Blend = 0.5f }, Halfway());
    Assert.Equal(new ColorLookup(_dusk) { Next = _faded, Blend = 1 }, End());
    Assert.Equal(["Colors: faded"], cycle.Describe());
    Assert.Equal(new ColorLookup(_faded, 0.5f), Halfway());
    Assert.Equal(["Colors: faded to none, 50%"], cycle.Describe());
    Assert.Equal(0, End().Amount);
    Assert.Empty(cycle.Describe());
    Assert.Equal(new ColorLookup(_dusk, 0.5f), Halfway());

    ColorLookup Halfway() {
      cycle.Advance();
      return End();
    }

    ColorLookup End() {
      cycle.Update(TableCycle.SECONDS / 2);
      return cycle.GetLookup();
    }
  }

  /// <summary>The colors at the start of a change are the ones that were there, whatever the table is called.</summary>
  [Fact]
  public void AChangeStartsWithWhatWasSeen() {
    var cycle = new TableCycle(_tables);
    for (var press = 0; press < 7; press++) {
      var before = Find();
      cycle.Advance();
      Assert.Equal(before, Find());
      cycle.Update(TableCycle.SECONDS);
    }

    ColorTableId? Find() {
      var lookup = cycle.GetLookup();
      return lookup.Amount == 0 ? null : lookup.Blend < 1 ? lookup.Table : lookup.Next;
    }
  }

  [Fact]
  public void IgnoresAnotherPressDuringAChange() {
    var cycle = new TableCycle(_tables);
    cycle.Advance();
    cycle.Update(TableCycle.SECONDS / 4);
    cycle.Advance();
    Assert.Equal(new ColorLookup(_dusk, 0.25f), cycle.GetLookup());
    cycle.Update(TableCycle.SECONDS);
    Assert.Equal(new ColorLookup(_dusk), cycle.GetLookup());
  }

  [Fact]
  public void StartsWithWhatWasAskedFor() {
    var cycle = new TableCycle(_tables, new TableChoice("faded"));
    Assert.Equal(new ColorLookup(_faded), cycle.GetLookup());
    cycle.Advance();
    cycle.Update(TableCycle.SECONDS);
    Assert.Equal(0, cycle.GetLookup().Amount);
  }

  /// <summary>It is still for a capture, and the first press takes it to its end.</summary>
  [Fact]
  public void KeepsAMixUntilTheNextChange() {
    var cycle = new TableCycle(_tables, new TableChoice("faded", "dusk", 0.25f));
    cycle.Update(TableCycle.SECONDS);
    Assert.Equal(new ColorLookup(_faded) { Next = _dusk, Blend = 0.25f }, cycle.GetLookup());
    cycle.Advance();
    cycle.Update(TableCycle.SECONDS / 4);
    Assert.Equal(0.5f, cycle.GetLookup().Blend);
    cycle.Update(TableCycle.SECONDS);
    Assert.Equal(["Colors: dusk"], cycle.Describe());
  }

  [Fact]
  public void ShowsAFileWithoutItsPath()
    => Assert.Equal(["Colors: night.cube"],
      new TableCycle([("looks/night.cube", _dusk)], new TableChoice("looks/night.cube")).Describe());

  [Fact]
  public void RefusesANameThatIsNotThere() {
    Assert.Throws<ArgumentException>(() => new TableCycle(_tables, new TableChoice("night.cube")));
    Assert.Throws<ArgumentException>(() => new TableCycle(_tables, new TableChoice("dusk", "night.cube", 0.5f)));
  }
}
