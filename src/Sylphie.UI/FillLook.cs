// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.UI;

/// <summary>Values of a <see cref="Fill" />, which may be between two of them.</summary>
/// <param name="Image">Image to show, or null for a plain color.</param>
/// <param name="Color">Color and opacity, which multiply the ones of the image.</param>
/// <param name="Radius">Radius of each corner.</param>
/// <param name="Border">Pixels of the image, from each edge, that keep their size.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct FillLook(ImageFile? Image, Vector4 Color, Corners Radius, float Border) {
  /// <summary>Color and opacity at the end of a gradient, or the same as <see cref="Color" />.</summary>
  internal Vector4 EndColor { get; init; } = Color;

  /// <summary>Where a gradient goes to.</summary>
  internal FillDirection Direction { get; init; }

  private bool IsPlain => Color == EndColor;

  /// <summary>Whether the color of the text multiplies the one here.</summary>
  internal bool IsMask { get; init; }

  /// <summary>
  ///   Returns what is between two backgrounds, where nothing is an invisible one. Between different images, or between
  ///   an image and a color, or between gradients with different directions, it is already the second.
  /// </summary>
  internal static FillLook? Mix(FillLook? from, FillLook? to, float amount) {
    if ((from ?? to) is not { } first ||
        (to ?? from) is not { } second) { return null; }

    if (from is null) { first = first.Hide(); }

    if (to is null) { second = second.Hide(); }

    // A plain color has no direction, so it uses the one of the other.
    var direction = second.IsPlain ? first.Direction : second.Direction;
    return first.Image != second.Image || !first.IsPlain && first.Direction != direction
      ? second
      : second with {
        Color = UiColor.Mix(first.Color, second.Color, amount),
        EndColor = UiColor.Mix(first.EndColor, second.EndColor, amount), Direction = direction,
        Radius = Corners.Mix(first.Radius, second.Radius, amount)
      };
  }

  /// <summary>Returns the background with its final color.</summary>
  internal FillLook In(Vector4 textColor)
    => this with { Color = Color * textColor, EndColor = EndColor * textColor, IsMask = false };

  /// <summary>Draws the background. An image stays straight.</summary>
  internal void Draw(Canvas canvas, Screen screen, RectangleF area, float slant) {
    if (Color.W <= 0 &&
        EndColor.W <= 0) { return; }

    if (Image is null) { canvas.Fill(area, Color, EndColor, Direction, Radius.Scale(screen.Scale), slant); }
    else if (Border > 0) { DrawFrame(canvas, screen, Image, area); }
    else { canvas.Paint(screen.Atlas.GetImage(Image), area, Color, Radius.Scale(screen.Scale)); }
  }

  private FillLook Hide()
    => this with { Color = Color with { W = 0 }, EndColor = EndColor with { W = 0 } };

  /// <summary>Uses a smaller version of the image when its corners shrink to less than half.</summary>
  private void DrawFrame(Canvas canvas, Screen screen, ImageFile file, RectangleF area) {
    var height = screen.Atlas.GetImage(file).Size.Y;
    var corner = MathF.Min(Border * screen.Scale, MathF.Min(area.Width, area.Height) / 2);
    var image = screen.Atlas.GetImage(file, height * corner / Border);
    var ratio = image.Size.Y / height;
    canvas.Paint(image, area, Color, Border * ratio, screen.Scale / ratio);
  }
}
