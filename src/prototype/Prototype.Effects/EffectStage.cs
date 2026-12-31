// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;
using Sylphie.Graphics;

namespace Prototype.Effects;

/// <summary>The scene of each effect. Nothing in them moves.</summary>
/// <remarks>It only writes to a frame, so everything here runs without a window.</remarks>
public sealed class EffectStage {
  private const float GROUND = 160;

  private readonly static uint[] _lamps = [
    0xFF3B1F, 0xFF6A1F, 0xFF9A2A, 0xFFC23C, 0xFFE27A, 0xF4F0E6, 0xBFD8FF, 0x7FB2FF, 0x4F8BFF
  ];

  private readonly static uint[] _hues = [0xD8342A, 0xE08A2C, 0xE5CF3A, 0x3FA34D, 0x2FA7A0, 0x2D55C8, 0x8A3FB5];

  private readonly MeshId _ball;
  private readonly MeshId _box;
  private readonly ImageId _image;
  private readonly MeshId _lamp;

  /// <summary>Prepares the scenes.</summary>
  /// <param name="meshes">The meshes of <see cref="Shapes.CreateAll" />, in the same order.</param>
  /// <param name="image">The image of <see cref="Pictures.CreateScene" />.</param>
  public EffectStage(IReadOnlyList<MeshId> meshes, ImageId image) {
    ArgumentNullException.ThrowIfNull(meshes);
    if (meshes.Count != 3) { throw new ArgumentException("The showcase has three meshes.", nameof(meshes)); }

    (_box, _ball, _lamp, _image) = (meshes[0], meshes[1], meshes[2], image);
  }

  /// <summary>Balls that glow in the scene of <see cref="ImageEffect.Bloom" />.</summary>
  public static int LampCount => _lamps.Length;

  /// <summary>Whether the scene of <see cref="ImageEffect.Air" /> has a sun.</summary>
  public bool HasSun { get; set; } = true;

  /// <summary>Whether the lanterns of the scene of <see cref="ImageEffect.Air" /> are lit.</summary>
  public bool HasLanterns { get; set; } = true;

  /// <summary>Returns how many meters the camera is zoomed in to see a scene well.</summary>
  public static float GetDefaultZoom(ImageEffect effect)
    => effect switch {
      ImageEffect.Occlusion or ImageEffect.Bloom => 5,
      ImageEffect.ColorGrading => 3,
      var _ => -3
    };

  /// <summary>Adds a scene to a frame, with its light.</summary>
  public void Fill(RenderFrame frame, ImageEffect effect) {
    ArgumentNullException.ThrowIfNull(frame);
    switch (effect) {
      case ImageEffect.Occlusion:
        FillOcclusion(frame);
        break;
      case ImageEffect.Bloom:
        FillBloom(frame);
        break;
      case ImageEffect.Fog:
        FillFog(frame);
        break;
      case ImageEffect.DepthOfField:
        FillDepthOfField(frame);
        break;
      case ImageEffect.ColorGrading:
        FillColorGrading(frame);
        break;
      case ImageEffect.Air:
        FillAir(frame);
        break;
      default:
        throw new ArgumentOutOfRangeException(nameof(effect), effect, "There is no such scene.");
    }
  }

  /// <summary>A weak sun and much light from everywhere, which is what the occlusion takes from the corners.</summary>
  private void FillOcclusion(RenderFrame frame) {
    SetLight(frame, 0.2f, new Vector3(0.52f, 0.55f, 0.62f), new Vector3(0.34f, 0.32f, 0.3f));
    AddBox(frame, 0xC9CDD2, new Vector3(0, -1, 0), new Vector3(GROUND, 1, GROUND));
    // The same cube of blocks in three sizes, with gaps between the blocks that grow with them.
    AddBlocks(frame, new Vector3(-0.8f, 0, 2.2f), 0.8f);
    AddBlocks(frame, new Vector3(1.7f, 0, 2.2f), 0.45f);
    AddBlocks(frame, new Vector3(3, 0, 2.2f), 0.2f);
    // Stairs against two walls, and a ball that touches the ground.
    AddBox(frame, 0xE4DDD2, new Vector3(0, 0, -2.6f), new Vector3(7.4f, 2.4f, 0.4f));
    AddBox(frame, 0xE4DDD2, new Vector3(-3.5f, 0, 0.8f), new Vector3(0.4f, 2.4f, 6.4f));
    for (var step = 0; step < 4; step++)
      AddBox(frame, 0xB9C4CE, new Vector3(-3 + step * 0.6f, 0, -1.6f), new Vector3(0.6f, 1.6f - step * 0.4f, 1.6f));

    AddMesh(frame, _ball, Color(0xC9A28A), new Vector3(2.4f, 0.6f, -0.9f), new Vector3(1.2f));
  }

  private void AddBlocks(RenderFrame frame, Vector3 place, float side) {
    for (var index = 0; index < 27; index++) {
      var (right, up, back) = (index % 3, index / 9, index / 3 % 3);
      var cell = new Vector3(right - 1, up, back - 1);
      AddBox(frame, 0xE8ECEF, place + cell * side, new Vector3(side * 0.94f));
    }
  }

  /// <summary>Almost no light, so that all that is seen is what glows.</summary>
  private void FillBloom(RenderFrame frame) {
    SetLight(frame, 0, new Vector3(0.14f, 0.15f, 0.2f), new Vector3(0.08f));
    AddBox(frame, 0x4A4E58, new Vector3(0, -1, 0), new Vector3(GROUND, 1, GROUND));
    for (var index = 0; index < _lamps.Length; index++) {
      // Along the screen, and each one brighter than the one before it.
      var place = new Vector3(1, 0, -1) * ((index - (_lamps.Length - 1) / 2f) * 1.05f);
      var color = Color(_lamps[index]);
      var light = 0.5f * MathF.Pow(1.4f, index);
      AddMesh(frame, _lamp, new Vector4(color.AsVector3() * light, 1), place + new Vector3(0, 0.6f, 0),
        new Vector3(1.2f));
      AddMesh(frame, _ball, Color(0x8890A0), place + new Vector3(1.2f, 0.45f, 1.2f), new Vector3(0.9f));
      frame.AddLight(new PointLight(place + new Vector3(0, 0.6f, 0), 4, color.AsVector3() * light));
    }
  }

  /// <summary>The same things in the four directions, so that each view has the same distances.</summary>
  private void FillFog(RenderFrame frame) {
    SetLight(frame, 1, new Vector3(0.42f, 0.44f, 0.58f), new Vector3(0.3f, 0.21f, 0.16f));
    AddBox(frame, 0x6A7D62, new Vector3(0, -1, 0), new Vector3(GROUND, 1, GROUND));
    AddBox(frame, 0xE9E2D4, Vector3.Zero, new Vector3(1.6f, 3.4f, 1.6f));
    for (var quarter = 0; quarter < 4; quarter++) {
      var turn = Matrix4x4.CreateRotationY(quarter * MathF.PI / 2);
      for (var ring = 1; ring <= 5; ring++) AddRing(frame, turn, ring);

      AddTogether(frame, turn);
    }
  }

  /// <summary>A floor with squares, for the blur to be seen along it, and one of each kind of thing in a cross over it.</summary>
  private void FillDepthOfField(RenderFrame frame) {
    const int SQUARES = 12;
    SetLight(frame, 1, new Vector3(0.42f, 0.44f, 0.58f), new Vector3(0.3f, 0.21f, 0.16f));
    AddBox(frame, 0x6A7D62, new Vector3(0, -1, 0), new Vector3(GROUND, 1, GROUND));
    for (var x = -SQUARES; x <= SQUARES; x++) {
      for (var z = -SQUARES; z <= SQUARES; z++)
        if ((x + z) % 2 == 0) {
          AddBox(frame, 0xD8CDB4, new Vector3(x * 1.5f, 0, z * 1.5f), new Vector3(1.5f, 0.02f, 1.5f));
        }
    }

    AddBox(frame, 0xE9E2D4, Vector3.Zero, new Vector3(1.2f, 2.4f, 1.2f));
    AddMesh(frame, _ball, Color(0xE07A4F), new Vector3(0, 2.9f, 0), Vector3.One);
    for (var quarter = 0; quarter < 4; quarter++) {
      var turn = Matrix4x4.CreateRotationY(quarter * MathF.PI / 2);
      AddLine(frame, turn, 6.5f);
      AddLine(frame, turn, 12);
      AddTall(frame, turn, 9.25f);
      AddLights(frame, turn, 13);
    }
  }

  /// <summary>
  ///   Small lights on a dark board, which show the shape of the blur. The ones below are opaque, and the ones above add
  ///   their color. Both are seen from the two sides of the board.
  /// </summary>
  private void AddLights(RenderFrame frame, Matrix4x4 turn, float distance) {
    const int COLUMNS = 4;
    const float MIDDLE = -5.6f;
    const float SIDE = 0.16f;
    const float LIGHT = 24; // The blur spreads it over about 16 times its area.
    var board = Matrix4x4.CreateScale(4.4f, 2.3f, 0.04f) * Matrix4x4.CreateRotationY(MathF.PI / 4) * turn;
    frame.AddInstance(_box,
      new MeshInstance(board * Matrix4x4.CreateTranslation(Beside(turn, distance, MIDDLE)), Color(0x23262E)));
    for (var column = 0; column < COLUMNS; column++) {
      var across = MIDDLE + (column - (COLUMNS - 1) / 2f) * 1.1f;
      var color = Color(_lamps[column * 2 + 1]).AsVector3();
      AddMesh(frame, _lamp, new Vector4(color * LIGHT, 1), Beside(turn, distance, across) + new Vector3(0, 0.55f, 0),
        new Vector3(SIDE));
      foreach (var side in new[] { -0.12f, 0.12f })
        frame.AddBillboard(new Billboard(Beside(turn, distance + side, across) + new Vector3(0, 1.65f, 0),
          new Vector2(SIDE), new Vector4(color, 1)) { IsAdditive = true, Emission = LIGHT - 1 });
    }
  }

  /// <summary>
  ///   Glass, a tree that is vanishing, and a glow, all of them so tall that the ground behind them is far from the focus.
  /// </summary>
  private void AddTall(RenderFrame frame, Matrix4x4 turn, float distance) {
    AddMesh(frame, _box, Color(0x4FA3D8) with { W = 0.35f }, Beside(turn, distance, -1.4f), new Vector3(0.9f, 5, 0.9f));
    AddTree(frame, Beside(turn, distance, 0.4f), 5, 0.4f);
    AddGlow(frame, Beside(turn, distance, 2.6f) + new Vector3(0, 3.6f, 0), 2.4f);
  }

  /// <summary>One of each kind of thing, side by side in front of one of the four places of the camera.</summary>
  private void AddLine(RenderFrame frame, Matrix4x4 turn, float distance) {
    AddBox(frame, 0xE07A4F, Beside(turn, distance, -2.2f), new Vector3(0.9f, 1.8f, 0.9f));
    AddTree(frame, Beside(turn, distance, -1.1f), 2.2f, 1);
    AddMesh(frame, _box, Color(0x4FA3D8) with { W = 0.5f }, Beside(turn, distance, 0), new Vector3(0.9f, 1.8f, 0.9f));
    AddTree(frame, Beside(turn, distance, 1.1f), 2.2f, 0.5f);
    AddSmoke(frame, Beside(turn, distance, 2.2f) + new Vector3(0, 1.1f, 0), 1.8f);
    for (var spark = 0; spark < 9; spark++)
      AddGlow(frame, Beside(turn, distance, 2.9f + spark % 3 * 0.25f) + new Vector3(0, 0.5f + spark * 0.15f, 0), 0.25f);
  }

  /// <summary>Returns a point of the ground in front of one of the four places of the camera, and then across its view.</summary>
  private static Vector3 Beside(Matrix4x4 turn, float distance, float across) {
    var toward = Vector3.Normalize(new Vector3(1, 0, 1));
    return Vector3.Transform(toward * distance + new Vector3(toward.X, 0, -toward.Z) * across, turn);
  }

  /// <summary>Houses in the light of a day, over a line of grays and one of hues, with lamps that are always on.</summary>
  private void FillColorGrading(RenderFrame frame) {
    SetLight(frame, 1, new Vector3(0.42f, 0.44f, 0.58f), new Vector3(0.3f, 0.21f, 0.16f));
    AddBox(frame, 0x6F8F5A, new Vector3(0, -1, 0), new Vector3(GROUND, 1, GROUND));
    var across = Vector3.Normalize(new Vector3(1, 0, -1));
    var toward = Vector3.Normalize(new Vector3(1, 0, 1));
    for (var index = 0; index < 7; index++) {
      var side = across * ((index - 3) * 1.2f);
      var gray = (uint)(index * 42);
      AddBox(frame, gray << 16 | gray << 8 | gray, toward * 5 + side, new Vector3(0.8f, 0.5f, 0.8f));
      AddBox(frame, _hues[index], toward * 3.6f + side, new Vector3(0.8f, 0.5f, 0.8f));
    }

    for (var index = 0; index < 3; index++) {
      var place = across * ((index - 1) * 4.2f) - toward * 1.5f;
      AddBox(frame, 0xE9DCC3, place, new Vector3(2.2f, 2, 2.2f));
      AddBox(frame, _hues[index * 2], place + new Vector3(0, 2, 0), new Vector3(2.6f, 0.5f, 2.6f));
      AddTree(frame, place + across * 2.1f - toward, 2.4f, 1);
      AddLamp(frame, place + toward * 2.1f + new Vector3(0, 0.9f, 0));
    }
  }

  /// <summary>
  ///   A low sun behind a wall with gaps and behind trees, lanterns in the shade of a wall without them, and towers that
  ///   the air does not cover. One of each kind of thing is where the light passes.
  /// </summary>
  private void FillAir(RenderFrame frame) {
    SetLight(frame, HasSun ? 0.9f : 0, new Vector3(0.11f, 0.13f, 0.2f), new Vector3(0.07f, 0.06f, 0.06f));
    frame.SunDirection = Vector3.Normalize(new Vector3(0.45f, 0.6f, -0.8f));
    AddBox(frame, 0x54634E, new Vector3(0, -1, 0), new Vector3(GROUND, 1, GROUND));
    for (var index = 0; index < 7; index++)
      AddBox(frame, 0xCFC4B0, new Vector3(-0.5f + index * 1.5f, 0, -4), new Vector3(0.75f, 3.4f, 0.5f));

    AddBox(frame, 0xCFC4B0, new Vector3(4, 3.4f, -4), new Vector3(9.75f, 0.5f, 0.5f));
    AddBox(frame, 0xB9AD9A, new Vector3(-5.4f, 0, -4), new Vector3(9, 4.6f, 0.5f));
    foreach (var place in new[] { new Vector2(11, -3), new Vector2(12.6f, -1), new Vector2(11.4f, 1) })
      AddTree(frame, new Vector3(place.X, 0, place.Y), 3.4f, 1);

    AddLantern(frame, new Vector3(-8, 0, -1.6f), 0xFFB45A, 4, 3);
    AddLantern(frame, new Vector3(-4.6f, 0, -2), 0x4FC3FF, 2.5f, 4);
    AddLantern(frame, new Vector3(-6.2f, 0, 1.4f), 0xFF5A7A, 6, 3);

    foreach (var place in new[] { new Vector2(5, 7), new Vector2(8, 4.6f), new Vector2(1.6f, 9) })
      AddBox(frame, 0xA8604A, new Vector3(place.X, 0, place.Y), new Vector3(1.3f, 6, 1.3f));

    for (var index = 0; index < 6; index++)
      AddBox(frame, 0x7E8CA0, new Vector3(-6 + index * 1.7f, 0, 7.5f - index % 3 * 1.6f),
        new Vector3(1, 0.5f + index * 0.45f, 1));

    AddMesh(frame, _box, Color(0x4FA3D8) with { W = 0.45f }, new Vector3(0.6f, 0, 1.4f), new Vector3(1.2f, 2, 1.2f));
    AddTree(frame, new Vector3(2.6f, 0, 1), 2.6f, 0.6f);
    AddSmoke(frame, new Vector3(4.4f, 1.4f, 0.6f), 2.2f);
    AddGlow(frame, new Vector3(6.2f, 0.7f, 0.2f), 1.4f);
    for (var spark = 0; spark < 9; spark++)
      AddGlow(frame, new Vector3(6 + spark % 3 * 0.25f, 1.2f + spark * 0.3f, 0.2f), 0.22f);
  }

  private void AddLantern(RenderFrame frame, Vector3 place, uint rgb, float radius, float strength) {
    var color = Color(rgb).AsVector3();
    AddBox(frame, 0x3A3D44, place, new Vector3(0.14f, 1.2f, 0.14f));
    AddMesh(frame, _lamp, new Vector4(color * (HasLanterns ? strength : 0.05f), 1), place + new Vector3(0, 1.35f, 0),
      new Vector3(0.4f));
    if (HasLanterns) {
      frame.AddLight(new PointLight(place + new Vector3(0, 1.35f, 0), radius, color * strength));
    }
  }

  private void AddLamp(RenderFrame frame, Vector3 place) {
    var color = Color(0xFFB45A).AsVector3();
    AddMesh(frame, _lamp, new Vector4(color * 4, 1), place, new Vector3(0.35f));
    frame.AddLight(new PointLight(place + new Vector3(0, 0.3f, 0), 4, color * 3));
  }

  /// <summary>One of each kind of thing, in a line that crosses the view and is farther in each ring.</summary>
  private void AddRing(RenderFrame frame, Matrix4x4 turn, int ring) {
    var distance = ring * 5;
    AddBox(frame, 0xE07A4F, At(turn, distance, -1.5f), new Vector3(1, 2.6f, 1));
    AddTree(frame, At(turn, distance, 3), 2.6f, 1);
    AddMesh(frame, _box, Color(0x4FA3D8) with { W = 0.5f }, At(turn, distance, 0), new Vector3(1.4f, 1.8f, 1.4f));
    AddSmoke(frame, At(turn, distance, 1.5f) + new Vector3(0, 1.3f, 0), 2.2f);
    AddGlow(frame, At(turn, distance, -3) + new Vector3(0, 1.3f, 0), 1.6f);
  }

  /// <summary>Each way to be transparent over the others, with the opaque box of the center behind all of them.</summary>
  private void AddTogether(RenderFrame frame, Matrix4x4 turn) {
    AddMesh(frame, _box, Color(0x4FA3D8) with { W = 0.4f }, Toward(turn, 1.5f), new Vector3(0.9f, 2.2f, 0.9f));
    AddTree(frame, Toward(turn, 2.4f), 2.2f, 0.6f);
    AddSmoke(frame, Toward(turn, 2.8f) + new Vector3(0, 1.7f, 0), 1.8f);
    AddGlow(frame, Toward(turn, 3.2f) + new Vector3(0, 1.4f, 0), 1.1f);
  }

  /// <summary>Returns a point of the ground, straight from the center to a side and then across.</summary>
  private static Vector3 At(Matrix4x4 turn, float distance, float across)
    => Vector3.Transform(new Vector3(across * 1.4f, 0, distance), turn);

  /// <summary>Returns a point of the ground between the center and one of the four places of the camera.</summary>
  private static Vector3 Toward(Matrix4x4 turn, float distance)
    => Vector3.Transform(Vector3.Normalize(new Vector3(1, 0, 1)) * distance, turn);

  private static void SetLight(RenderFrame frame, float sun, Vector3 sky, Vector3 ground) {
    frame.SunDirection = Vector3.Normalize(new Vector3(0.35f, 0.85f, 0.6f));
    frame.SunColor = new Vector3(1.6f, 1.25f, 0.9f) * sun;
    (frame.AmbientSky, frame.AmbientGround) = (sky, ground);
  }

  private void AddTree(RenderFrame frame, Vector3 place, float height, float opacity)
    => frame.AddBillboard(new Billboard(place, new Vector2(height * 0.8f, height), Color(0x4F8A4A) with { W = opacity }) {
      Image = _image, Source = Pictures.Tree, Pivot = new Vector2(0.5f, 0), Facing = BillboardFacing.Upright,
      Cutoff = 0.5f, CastsShadow = true, Lighting = BillboardLighting.Full
    });

  private void AddSmoke(RenderFrame frame, Vector3 place, float side)
    => frame.AddBillboard(new Billboard(place, new Vector2(side), Color(0xB8B4C8) with { W = 0.8f }) {
      Image = _image, Source = Pictures.Cloud, Lighting = BillboardLighting.Ambient
    });

  private void AddGlow(RenderFrame frame, Vector3 place, float side)
    => frame.AddBillboard(new Billboard(place, new Vector2(side), Color(0xFFA040)) {
      Image = _image, Source = Pictures.Cloud, IsAdditive = true, Emission = 2
    });

  private void AddBox(RenderFrame frame, uint color, Vector3 place, Vector3 size)
    => AddMesh(frame, _box, Color(color), place, size);

  private static void AddMesh(RenderFrame frame, MeshId mesh, Vector4 tint, Vector3 place, Vector3 size)
    => frame.AddInstance(mesh,
      new MeshInstance(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(place), tint));

  private static Vector4 Color(uint rgb)
    => LinearColor.FromRgb(rgb);
}
