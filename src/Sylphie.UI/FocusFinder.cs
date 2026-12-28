// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.UI.Elements;

namespace Sylphie.UI;

/// <summary>Chooses the next control in a direction.</summary>
internal static class FocusFinder {
  /// <summary>How much worse it is to be beside the way than farther along it.</summary>
  private const float SIDE_COST = 3;

  /// <summary>Returns the best control in a direction, or null. What is in the same scroll comes first.</summary>
  internal static Element? FindNext(List<Element> controls, Element current, Direction direction) {
    var scope = ScrollElement.FindAround(current);
    while (true) {
      var next = FindNext(controls, current, direction, scope);
      if (next is not null ||
          scope is null) { return next; }

      scope = ScrollElement.FindAround(scope.Parent);
    }
  }

  private static Element? FindNext(List<Element> controls, Element current, Direction direction, ScrollElement? scope) {
    Element? best = null;
    var least = (Cost: float.PositiveInfinity, Offset: float.PositiveInfinity);
    var from = Turn(current.Area, direction);
    foreach (var control in controls) {
      if (control == current ||
          GetVisibleArea(control, scope) is not { } area) { continue; }

      var to = Turn(area, direction);
      var ahead = to.Left - from.Right;
      // Neighbors may touch, and styles may make them overlap a little.
      if (to.Left < (from.Left + from.Right) / 2 ||
          to.Right <= from.Right) { continue; }

      var side = MathF.Max(0, MathF.Max(to.Top - from.Bottom, from.Top - to.Bottom));
      var offset = MathF.Abs(to.Top + to.Bottom - from.Top - from.Bottom);
      var cost = (MathF.Max(0, ahead) + side * SIDE_COST, offset);
      if (cost.CompareTo(least) < 0) { (best, least) = (control, cost); }
    }

    return best;
  }

  /// <summary>Returns the control closest to a place, or null if there are none.</summary>
  internal static Element? FindNearest(List<Element> controls, RectangleF place) {
    Element? best = null;
    var least = float.PositiveInfinity;
    foreach (var control in controls) {
      var distance = Vector2.DistanceSquared(GetCenter(control.Area), GetCenter(place));
      if (distance < least) { (best, least) = (control, distance); }
    }

    return best;
  }

  /// <summary>Returns the part of a control that the scrolls inside a scope show, or null if there is none.</summary>
  private static RectangleF? GetVisibleArea(Element control, ScrollElement? scope) {
    var area = control.Area;
    var scroll = ScrollElement.FindAround(control);
    while (scroll != scope) {
      // It is outside the scope.
      if (scroll is null) { return null; }

      area.Intersect(scroll.Viewport);
      if (area.IsEmpty) { return null; }

      scroll = ScrollElement.FindAround(scroll.Parent);
    }

    return area;
  }

  private static Vector2 GetCenter(RectangleF area)
    => new(area.X + area.Width / 2, area.Y + area.Height / 2);

  /// <summary>Turns an area so that the direction becomes the right.</summary>
  private static RectangleF Turn(RectangleF area, Direction direction)
    => direction switch {
      Direction.Left => RectangleF.FromLTRB(-area.Right, area.Top, -area.Left, area.Bottom),
      Direction.Up => RectangleF.FromLTRB(-area.Bottom, area.Left, -area.Top, area.Right),
      Direction.Down => RectangleF.FromLTRB(area.Top, area.Left, area.Bottom, area.Right),
      var _ => area
    };
}
