// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Graphics;
using Sylphie.UI;

namespace Prototype.Effects.Tests;

public sealed class ResolutionPanelTests {
  private readonly static SceneResolution _large = SceneResolution.FromHeight(360, ImageFilter.Nearest);

  [Fact]
  public void GoesThroughTheChoicesAndComesBack() {
    var shown = new List<SceneResolution> { SceneResolution.Window };
    for (var press = 0; press < 4; press++) shown.Add(ResolutionPanel.GetNext(shown[^1]));

    Assert.Equal([
      SceneResolution.Window, SceneResolution.FromScale(0.75f), SceneResolution.FromScale(0.5f), _large,
      SceneResolution.Window
    ], shown);
  }

  /// <summary>One of the command line is not in the list.</summary>
  [Fact]
  public void GoesToTheWindowAfterAnotherOne()
    => Assert.Equal(SceneResolution.Window, ResolutionPanel.GetNext(SceneResolution.FromScale(0.3f)));

  /// <summary>What was asked for is not always what is drawn.</summary>
  [Fact]
  public void SaysWhatWasAskedForAndWhatIsDrawn() {
    Assert.Equal(["Scene: 800 × 450", "Window: 1600 × 900, 2 times as large", "Asked for: height of 360, nearest"],
      ResolutionPanel.Describe(_large, 1600, 900));
    Assert.Equal(["Scene: 801 × 451", "Window: 1601 × 901, 2 times as large", "Asked for: height of 360, nearest"],
      ResolutionPanel.Describe(_large, 1601, 901));
    Assert.Equal(
      ["Scene: 1200 × 675", "Window: 1600 × 900, 1.33 times as large", "Asked for: 75% of the window, linear"],
      ResolutionPanel.Describe(SceneResolution.FromScale(0.75f), 1600, 900));
    Assert.Equal(["Scene: 640 × 350", "Window: 640 × 350, the same size", "Asked for: height of 360, nearest"],
      ResolutionPanel.Describe(_large, 640, 350));
  }

  /// <summary>So that a capture without another resolution has nothing over the scene that it did not have before.</summary>
  [Fact]
  public void SaysNothingAboutTheWindow()
    => Assert.Empty(ResolutionPanel.Describe(SceneResolution.Window, 1600, 900));

  [Fact]
  public void StaysInsideTheWindow() {
    var canvas = new Canvas(ShowcaseFont.Load());
    canvas.Begin(new Vector2(1600, 900));
    ResolutionPanel.Draw(canvas, SceneResolution.Window);
    Assert.Empty(canvas.Quads);
    ResolutionPanel.Draw(canvas, _large);
    var panel = canvas.Quads[0].Area;
    Assert.True(canvas.Quads.Count > 50);
    Assert.Equal((24, 876), (panel.Left, panel.Bottom));
    Assert.All(canvas.Quads, quad => Assert.True(panel.Contains(quad.Area)));
  }
}
