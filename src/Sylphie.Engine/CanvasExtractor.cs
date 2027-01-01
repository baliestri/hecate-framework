// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Sylphie.Graphics;
using Sylphie.UI;

namespace Sylphie.Engine;

/// <summary>Copies the interface to the frame that will be rendered.</summary>
public static class CanvasExtractor {
  /// <summary>Adds the rectangles of the canvas to the frame, over the ones already there.</summary>
  [SuppressMessage("ReSharper", "ForCanBeConvertedToForeach",
    Justification = "An enumerator of the interface would create garbage in each frame.")]
  public static void Extract(Canvas canvas, RenderFrame frame) {
    ArgumentNullException.ThrowIfNull(canvas);
    ArgumentNullException.ThrowIfNull(frame);
    var quads = canvas.Quads;
    // An index, unlike an enumerator of the interface, creates no garbage in each frame.
    for (var index = 0; index < quads.Count; index++) {
      var quad = quads[index];
      var overlay = new OverlayQuad(quad.Area, quad.Source, quad.Color, quad.Clip,
        ToVector(quad.Radius)) {
        EndColor = quad.EndColor, Offset = quad.Offset, Blur = quad.Blur, Spread = quad.Spread,
        Direction = ToVector(quad.Direction), Thickness = quad.Thickness, Hollow = quad.IsOutside ? 1 : 0,
        Range = quad.Range
      };
      if (quad is { ClipShape: null, Sector: null, Slant: 0, Saturation: 1 }) { frame.AddOverlay(overlay); }
      else { frame.AddOverlay(overlay, ToCut(quad)); }
    }
  }

  private static OverlayCut ToCut(in UiQuad quad) {
    var (shape, sector) = (quad.ClipShape ?? default, quad.Sector ?? new Sector(Vector2.Zero, 1));
    return new OverlayCut {
      Area = shape.Area, Radii = ToVector(shape.Radius), AreaSlant = MathF.Tan(shape.Slant), Center = sector.Center,
      Amount = sector.Amount, Slant = MathF.Tan(quad.Slant), Saturation = quad.Saturation
    };
  }

  private static Vector4 ToVector(Corners radius)
    => new(radius.TopLeft, radius.TopRight, radius.BottomRight, radius.BottomLeft);

  private static Vector2 ToVector(FillDirection direction)
    => direction switch {
      FillDirection.Left => new Vector2(-1, 0),
      FillDirection.Up => new Vector2(0, -1),
      FillDirection.Down => new Vector2(0, 1),
      var _ => new Vector2(1, 0)
    };
}
