// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Animation;
using Sylphie.Assets;

namespace Prototype.Images;

/// <summary>What is in the files of the images, which <c>Assets/build_images.py</c> draws.</summary>
public static class Pictures {
  /// <summary>Pixels of a frame of the traveler.</summary>
  public readonly static Vector2 TravelerPixels = new(16, 24);

  /// <summary>Pixels of each plant.</summary>
  public readonly static Vector2 PlantPixels = new(32, 32);

  /// <summary>Pixels of a frame of the chest.</summary>
  public readonly static Vector2 ChestPixels = new(24, 24);

  /// <summary>Pixels of the image of the small parts.</summary>
  public readonly static Vector2 PartsPixels = new(16, 8);

  private readonly static ImageGrid _traveler = new(4, 2);
  private readonly static ImageGrid _chest = new(5, 1);
  private readonly static ImageGrid _plants = new(3, 1);

  /// <summary>File and filter of each <see cref="Picture" />.</summary>
  public static IReadOnlyList<(string File, ImageFilter Filter)> Files { get; } = [
    ("traveler.png", ImageFilter.Nearest), ("traveler.png", ImageFilter.Linear), ("chest.png", ImageFilter.Nearest),
    ("plants.png", ImageFilter.Nearest), ("sign.png", ImageFilter.Nearest), ("fern.png", ImageFilter.Linear),
    ("circle.png", ImageFilter.Linear), ("glow.png", ImageFilter.Linear), ("parts.png", ImageFilter.Nearest),
    ("parts.png", ImageFilter.Linear), ("tiles.png", ImageFilter.Nearest)
  ];

  /// <summary>The traveler walks to the right of the image.</summary>
  public static FrameClip Walk { get; } = new([
    new ImageFrame(_traveler.GetSource(0, 0), 0.16f), new ImageFrame(_traveler.GetSource(1, 0), 0.14f),
    new ImageFrame(_traveler.GetSource(2, 0), 0.16f), new ImageFrame(_traveler.GetSource(3, 0), 0.14f)
  ]);

  /// <summary>The traveler stands and blinks, which takes much less time than the wait.</summary>
  public static FrameClip Stand { get; } = new([
    new ImageFrame(_traveler.GetSource(0, 1), 2.4f), new ImageFrame(_traveler.GetSource(1, 1), 0.12f)
  ]);

  /// <summary>The chest opens and stays open.</summary>
  public static FrameClip Open { get; } = CreateChest(PlaybackMode.Once);

  /// <summary>The chest opens again and again.</summary>
  public static FrameClip OpenAlways { get; } = CreateChest(PlaybackMode.Loop);

  /// <summary>Parts of <see cref="Picture.Parts" />, in pixels: one, a square, and one that is wider than tall.</summary>
  public static IReadOnlyList<Rectangle> SmallParts { get; } = [new(1, 1, 1, 1), new(4, 1, 2, 2), new(9, 1, 4, 3)];

  /// <summary>Returns one of the three plants: a tree, a bush, or flowers.</summary>
  public static RectangleF GetPlant(int index)
    => _plants.GetSource(index, 0);

  /// <summary>Returns the same part seen in a mirror.</summary>
  public static RectangleF Mirror(RectangleF source)
    => source with { X = source.Right, Width = -source.Width };

  /// <summary>Returns the part that some pixels of an image are.</summary>
  /// <param name="pixels">Pixels, from the top left.</param>
  /// <param name="size">Size of the whole image, in pixels.</param>
  public static RectangleF GetSource(Rectangle pixels, Vector2 size)
    => new(pixels.X / size.X, pixels.Y / size.Y, pixels.Width / size.X, pixels.Height / size.Y);

  /// <summary>
  ///   Returns how tall a rectangle that stands must be for the pixels of its image to be square on the screen, because a
  ///   camera that looks down sees it shorter. It needs a camera that does not lean to a side. With a perspective, they
  ///   are square only at the center of the screen.
  /// </summary>
  /// <param name="width">Width in meters.</param>
  /// <param name="pixels">Size of the frame, in pixels.</param>
  /// <param name="viewer">Unit vector from the scene to the camera.</param>
  public static float GetHeight(float width, Vector2 pixels, Vector3 viewer) {
    var height = width * pixels.Y / pixels.X;
    var projection = MathF.Sqrt(MathF.Max(0, 1 - viewer.Y * viewer.Y));
    return projection > 0.0001f ? height / projection : height;
  }

  private static FrameClip CreateChest(PlaybackMode mode)
    => new([
      new ImageFrame(_chest.GetSource(0, 0), 0.6f), new ImageFrame(_chest.GetSource(1, 0), 0.1f),
      new ImageFrame(_chest.GetSource(2, 0), 0.1f), new ImageFrame(_chest.GetSource(3, 0), 0.12f),
      new ImageFrame(_chest.GetSource(4, 0), 0.6f)
    ], mode);
}
