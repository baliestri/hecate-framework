// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>
///   Rectangle in the world with a color or an image, such as a particle, a person, or a sign. What is in front of it
///   hides it.
/// </summary>
/// <param name="Position">Place of the <see cref="Pivot" /> in the world.</param>
/// <param name="Size">Width and height in meters. Without one of them, it does not appear.</param>
/// <param name="Color">
///   Linear color, with the opacity in W. Both multiply the ones of the image. With an opacity of zero or less, or that
///   is not a number, it does not appear.
/// </param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct Billboard(Vector3 Position, Vector2 Size, Vector4 Color) {
  /// <summary>
  ///   Point of the rectangle that stays at the position and that it turns around, from (0, 0) at the bottom left to
  ///   (1, 1) at the top right. The default is the center.
  /// </summary>
  public Vector2 Pivot { get; init; } = new(0.5f);

  /// <summary>Which way it is turned.</summary>
  public BillboardFacing Facing { get; init; }

  /// <summary>
  ///   Turn of a <see cref="BillboardFacing.Fixed" /> one. Without any, its width goes along X, its height along Y, and
  ///   its front looks to Z.
  /// </summary>
  public Quaternion Orientation { get; init; } = Quaternion.Identity;

  /// <summary>Radians that it is turned on its own plane, counterclockwise.</summary>
  public float Rotation { get; init; }

  /// <summary>Image to show, or null for the color alone.</summary>
  public ImageId? Image { get; init; }

  /// <summary>Part of the image to show, from (0, 0) at the top left to (1, 1) at the bottom right.</summary>
  public RectangleF Source { get; init; } = new(0, 0, 1, 1);

  /// <summary>Light of its own, which is added to the one that it receives. It can go above one, which glows.</summary>
  public float Emission { get; init; }

  /// <summary>What lights it.</summary>
  public BillboardLighting Lighting { get; init; }

  /// <summary>Whether it adds its color to what is behind it, such as fire, instead of covering it, such as smoke.</summary>
  public bool IsAdditive { get; init; }

  /// <summary>
  ///   Least alpha of the image that appears, up to one. What appears is solid, so it hides what is behind it. The opacity
  ///   of <see cref="Color" /> does not change the shape. With zero, there is no mask, and the image is blended.
  /// </summary>
  public float Cutoff { get; init; }

  /// <summary>Whether the sun casts a shadow with the shape of the mask, which <see cref="Cutoff" /> must give.</summary>
  public bool CastsShadow { get; init; }

  /// <summary>Whether it needs more than a particle does: a direction of its own, a mask, or the light of the scene.</summary>
  internal bool IsCard => Facing is not BillboardFacing.Camera || Cutoff > 0 || Lighting is BillboardLighting.Full;

  /// <summary>Whether it hides what is behind it.</summary>
  internal bool IsSolid => Cutoff > 0 && Color.W >= 1;

  /// <summary>Whether there is something to draw.</summary>
  internal bool IsVisible => Color.W > 0 && Size is { X: > 0, Y: > 0 };
}
