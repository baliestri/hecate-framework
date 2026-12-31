// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Collections.Immutable;
using System.Drawing;
using System.Numerics;
using Sylphie.Animation;

namespace Prototype.Hd2d;

/// <summary>Parts of the drawings, and how long each one appears.</summary>
/// <remarks>The durations are the ones of the <c>.aseprite</c> files, and a test compares them.</remarks>
public static class Pictures {
  /// <summary>Pixels of the drawings in each meter.</summary>
  private const float PIXELS_PER_METER = 20;

  private const int PLANT_COLUMNS = 4;

  /// <summary>Views of a character, which are the rows of the sheet.</summary>
  private const int VIEWS = 5;

  /// <summary>Which one of the <see cref="Files" /> has the plants.</summary>
  public const int PLANTS = 2;

  /// <summary>Size of a frame, in pixels. The body is smaller, and stands in the middle of the last row.</summary>
  public readonly static Vector2 CharacterPixels = new(24, 40);

  /// <summary>
  ///   Size of the drawing of a plant, in pixels. The small ones only fill the middle of the last rows.
  /// </summary>
  public readonly static Vector2 PlantPixels = new(72, 92);

  private readonly static ImageGrid _plants = new(PLANT_COLUMNS, 4);
  private readonly static ImageGrid _walker = new(6, VIEWS);
  private readonly static ImageGrid _villagers = new(2, VIEWS * 2);

  /// <summary>The sheets, from the directory of the program.</summary>
  public static IReadOnlyList<string> Files { get; } =
    ["Assets/Characters/walker.png", "Assets/Characters/villagers.png", "Assets/Plants/plants.png"];

  /// <summary>Clips of the character that the player moves: the ones who stand, and then the ones who walk.</summary>
  private static ImmutableArray<FrameClip> WalkerClips { get; } = [
    .. CreateClips(_walker, 0, 0, 1.1f, 0.8f), .. CreateClips(_walker, 0, 2, 0.11f, 0.11f, 0.11f, 0.11f)
  ];

  /// <summary>Clips of the villagers, who only stand.</summary>
  private static ImmutableArray<FrameClip> VillagerClips { get; } = [
    .. CreateClips(_villagers, 0, 0, 1.3f, 0.9f), .. CreateClips(_villagers, VIEWS, 0, 0.9f, 0.7f)
  ];

  /// <summary>Returns the part with a plant.</summary>
  public static RectangleF GetPlant(PlantKind kind)
    => _plants.GetSource((int)kind % PLANT_COLUMNS, (int)kind / PLANT_COLUMNS);

  /// <summary>Returns which one of the <see cref="Files" /> has someone.</summary>
  public static int GetFile(Person person)
    => person is Person.Walker ? 0 : 1;

  /// <summary>Returns the frames of someone who stands.</summary>
  public static FrameClip GetStand(Person person, View view)
    => person is Person.Walker
      ? WalkerClips[(int)view]
      : VillagerClips[(person - Person.FirstVillager) * VIEWS + (int)view];

  /// <summary>Returns the frames of the character that the player moves, while they walk.</summary>
  public static FrameClip GetWalk(View view)
    => WalkerClips[VIEWS + (int)view];

  /// <summary>Returns the same part seen in a mirror.</summary>
  public static RectangleF Mirror(RectangleF source)
    => source with { X = source.Right, Width = -source.Width };

  /// <summary>
  ///   Returns the size, in meters, of a drawing that stands. It is taller than its pixels say, because a camera that
  ///   looks down sees it shorter, and the pixels must look square.
  /// </summary>
  /// <param name="pixels">Size of the drawing, in pixels.</param>
  /// <param name="viewer">Unit vector from the scene to the camera.</param>
  public static Vector2 GetSize(Vector2 pixels, Vector3 viewer)
    => pixels with { Y = pixels.Y / MathF.Sqrt(1 - viewer.Y * viewer.Y) } / PIXELS_PER_METER;

  /// <summary>Returns a clip for each view, whose frames are next to each other in the row of the view.</summary>
  private static IEnumerable<FrameClip> CreateClips(ImageGrid grid, int row, int column, params float[] seconds)
    => Enumerable.Range(row, VIEWS).Select(view
      => new FrameClip([
        .. seconds.Select((time, index) => new ImageFrame(grid.GetSource(column + index, view), time))
      ]));
}
