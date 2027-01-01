// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Prototype.Liquids;

/// <summary>What a preset shows.</summary>
/// <remarks>It only writes to a frame, so everything here runs without a window.</remarks>
public sealed class LiquidStage {
  /// <summary>Height of the water of the pond.</summary>
  public const float LEVEL = -0.12f;

  /// <summary>Meters of each side of the surface of the pond, which goes under the ground around it.</summary>
  public const float POND_SIDE = 17;

  /// <summary>Meters of each side of the surface of a tank, which goes into its walls.</summary>
  public const float TANK_SIDE = 3.4f;

  private const float FLOOR = -0.9f;
  private const float PIXELS = 12; // For each meter of an image.
  private const float SHEET = 0.47f; // Meters of water of the slope, which are also the ones that fall.
  private const uint ROCK = 0x86807C;
  private const uint WOOD = 0x6E4A2C;

  private readonly static Liquid _blue = new(LinearColor.FromRgb(0x2060C0)) { Clarity = 1.2f };
  private readonly static Liquid _green = new(LinearColor.FromRgb(0x30B060)) { Clarity = 1.2f };
  private readonly static Liquid _mud = new(LinearColor.FromRgb(0x6B4A2E));

  /// <summary>The liquids of the tanks. The last one has its colors in the image of its mesh.</summary>
  private readonly static Liquid[] _materials = [
    new(LinearColor.FromRgb(0x4FB5B0)) {
      Clarity = 2.5f, Foam = 0.05f, FoamRoughness = 0.5f, Ripples = 0.4f, Shine = 1
    },
    WaterMix.Create(LiquidLook.Windy),
    new(LinearColor.FromRgb(0x5D6B2C)) {
      Clarity = 0.2f, Foam = 0.05f, FoamRoughness = 1, Crests = 0.2f, Ripples = 0.35f, Shine = 0.6f
    },
    _mud with { Crests = 0.2f, Ripples = 0.35f, Shine = 0.25f },
    new(LinearColor.FromRgb(0xFF6A14)) { Crests = 0.6f, Ripples = 1, Emission = 0.45f },
    new(Vector4.One) { Emission = 1.1f, ImageSize = 4 }
  ];

  /// <summary>Where the lamps of each preset are, over the ground.</summary>
  private readonly static Vector2[] _pondLamps = [new(-7.6f, 1.6f), new(1.5f, -7.8f), new(7.4f, -3.4f), new(4.6f, 7)];

  private readonly static Vector2[] _otherLamps = [new(-8, -6), new(8, -6), new(-8, 6), new(8, 6)];

  private readonly static Vector2[] _reeds = [
    new(-4.6f, 2.8f), new(-4.1f, 3.4f), new(-5, 2.1f), new(4.9f, -2.5f), new(5.3f, -1.9f), new(4.4f, -3.1f)
  ];

  private readonly static Vector2[] _riverLamps = [new(-3, -5.5f), new(3, -2.2f), new(-4.6f, 2.6f), new(5.4f, 1.4f)];

  /// <summary>Reeds of the river, in the water close to its sides.</summary>
  private readonly static Vector2[] _riverReeds = [
    new(3.2f, 1.9f), new(2.9f, 2.5f), new(-3.3f, 0.6f), new(-3, 2.2f), new(-1.1f, 5), new(0.7f, -5.4f)
  ];

  /// <summary>Rocks in the river: where they are in X and Z, and how large they are.</summary>
  private readonly static Vector3[] _rocks = [
    new(0.5f, -3, 0.5f), new(-1.1f, -6.2f, 0.6f), new(-2.3f, 1.3f, 0.8f), new(1.7f, 2.6f, 0.6f), new(0.9f, 6.3f, 0.5f)
  ];

  private readonly static Vector2[] _birds = [new(2.3f, -1.1f), new(-1.8f, 3.4f), new(-3.4f, -3.6f)];
  private readonly StageImages _images;
  private readonly StageMeshes _meshes;
  private readonly LiquidPreset _preset;
  private readonly RiverSpray _spray = new();

  /// <summary>Creates what a preset shows.</summary>
  /// <param name="meshes">Meshes of the renderer.</param>
  /// <param name="images">Images of the renderer.</param>
  /// <param name="preset">What to show.</param>
  public LiquidStage(StageMeshes meshes, StageImages images, LiquidPreset preset) {
    ArgumentNullException.ThrowIfNull(meshes);
    ArgumentNullException.ThrowIfNull(images);
    (_meshes, _images, _preset) = (meshes, images, preset);
  }

  /// <summary>Whether the liquids are there.</summary>
  public bool HasLiquids { get; set; } = true;

  /// <summary>Opacity of the wall in front of the water, and of the crates.</summary>
  public float Opacity { get; set; } = 1;

  /// <summary>Liquid of the pond and of the river.</summary>
  public Liquid Water { get; set; } = WaterMix.Create(LiquidLook.Windy);

  /// <summary>How fast the river runs.</summary>
  public RiverFlow Flow { get; init; } = new(1, 0);

  /// <summary>Liquids of the parts of the river.</summary>
  public (Liquid Slope, Liquid Fall, Liquid Pool) River {
    get
    {
      var water = Water with { Shift = Flow.Shift };
      // What is seen through the edge of the slope and through the fall is far behind, and the sides of the fall touch
      // nothing.
      var slope = water with { Thickness = SHEET };
      return (slope, slope with { Foam = 0 }, water);
    }
  }

  /// <summary>What lights the scene.</summary>
  public LiquidLight Light { get; set; }

  /// <summary>Effects that also change the color of the liquids.</summary>
  public LiquidEffects Effects { get; set; }

  /// <summary>Whether corners are darker.</summary>
  public bool HasOcclusion { get; set; } = true;

  /// <summary>Advances the river. Nothing else here remembers the last frame.</summary>
  public void Update(float seconds) {
    if (_preset is not LiquidPreset.River) { return; }

    Flow.Update(seconds);
    _spray.Update(Flow.Current, seconds);
  }

  /// <summary>Adds the scene to the frame, which the caller clears and gives a camera.</summary>
  /// <param name="frame">Frame to add it to.</param>
  /// <param name="camera">Camera that sees it.</param>
  /// <param name="time">Seconds since the start.</param>
  public void Fill(RenderFrame frame, ICamera camera, double time) {
    ArgumentNullException.ThrowIfNull(frame);
    ArgumentNullException.ThrowIfNull(camera);
    frame.Time = time;
    AddLights(frame);
    frame.AmbientOcclusion = HasOcclusion ? AmbientOcclusion.Default : AmbientOcclusion.Disabled;
    frame.Air = (Effects & LiquidEffects.Air) is not LiquidEffects.None
      ? new Air(Vector3.One, 0.03f, FLOOR, 4)
      : Air.Disabled;
    frame.DepthOfField = (Effects & LiquidEffects.Focus) is not LiquidEffects.None
      ? new DepthOfField(camera.Distance, 1.5f, 0.3f)
      : DepthOfField.Disabled;
    switch (_preset) {
      case LiquidPreset.Pond:
        AddPond(frame, (float)time);
        break;
      case LiquidPreset.Materials:
        AddMaterials(frame);
        break;
      case LiquidPreset.River:
        AddRiver(frame);
        break;
      default:
        AddOverlap(frame, (float)time);
        break;
    }
  }

  private static Vector4 GetColor(uint rgb, float opacity = 1)
    => LinearColor.FromRgb(rgb) with { W = opacity };

  private void AddLights(RenderFrame frame) {
    var isNight = Light is LiquidLight.Night;
    frame.SunDirection = Vector3.Normalize(new Vector3(-0.35f, 0.9f, 0.65f));
    frame.SunColor = isNight ? new Vector3(0.1f, 0.14f, 0.26f) : new Vector3(0.96f, 0.85f, 0.68f);
    frame.AmbientSky = isNight ? new Vector3(0.07f, 0.09f, 0.18f) : new Vector3(0.34f, 0.37f, 0.46f);
    frame.AmbientGround = isNight ? new Vector3(0.03f, 0.03f, 0.06f) : new Vector3(0.22f, 0.19f, 0.16f);
    var lamps = _preset switch {
      LiquidPreset.Pond => _pondLamps,
      LiquidPreset.River => _riverLamps,
      var _ => _otherLamps
    };
    foreach (var place in lamps) AddLamp(frame, place, isNight);

    // What the lava gives to what is around it. The renderer only makes the surface brighter.
    if (!isNight ||
        _preset is not LiquidPreset.Materials) { return; }

    frame.AddLight(new PointLight(new Vector3(0, 0.7f, 1.8f), 4, new Vector3(2, 0.3f, 0.02f)));
    frame.AddLight(new PointLight(new Vector3(3.6f, 0.7f, 1.8f), 4, new Vector3(2, 0.3f, 0.02f)));
  }

  /// <summary>Adds a post with a lamp, which only shines at night.</summary>
  private void AddLamp(RenderFrame frame, Vector2 place, bool isLit) {
    const float HEIGHT = 1.5f;
    var bottom = _preset switch {
      LiquidPreset.Pond => 0,
      LiquidPreset.River => RiverShapes.GetHeight(place.X, place.Y),
      var _ => FLOOR
    };
    AddBox(frame, new Vector3(0.14f, HEIGHT, 0.14f), new Vector3(place.X, bottom, place.Y), 0x4C3220);
    var head = Matrix4x4.CreateScale(0.34f, 0.42f, 0.34f);
    var top = new Vector3(place.X, bottom + HEIGHT, place.Y);
    var color = isLit ? new Vector4(1, 0.72f, 0.36f, 1) : new Vector4(0.7f, 0.68f, 0.6f, 1);
    frame.AddInstance(isLit ? _meshes.Lamp : _meshes.Box,
      new MeshInstance(head * Matrix4x4.CreateTranslation(top), color));
    if (isLit) { frame.AddLight(new PointLight(top + new Vector3(0, 0.2f, 0), 9, new Vector3(3, 1.4f, 0.35f))); }
  }

  private void AddPond(RenderFrame frame, float time) {
    frame.AddInstance(_meshes.Ground, new MeshInstance(Matrix4x4.Identity, Vector4.One));
    AddLiquid(frame, _meshes.Pond, Matrix4x4.CreateTranslation(0, LEVEL, 0), Water);
    foreach (var place in _reeds) AddImage(frame, _images.Reeds, place);

    foreach (var place in _birds) AddImage(frame, _images.Bird, place);

    AddPier(frame);
    // One floats, and the other is on the bottom.
    var crate = GetColor(0xA9743F, Opacity);
    var floating = Matrix4x4.CreateFromYawPitchRoll(0.4f, 0.12f * MathF.Sin(time), 0.2f);
    AddBox(frame, Matrix4x4.CreateTranslation(0, -0.5f, 0) * floating, new Vector3(1.2f, LEVEL + 0.1f, 2.7f), crate);
    AddBox(frame, Matrix4x4.CreateRotationY(0.9f), new Vector3(-0.6f, Shapes.GetHeight(-0.6f, 0.9f), 0.9f), crate);
    // In front of the water, so what is behind it when it vanishes is a liquid.
    var wall = Matrix4x4.CreateScale(3.4f, 1.8f, 0.3f) * Matrix4x4.CreateRotationY(MathF.PI / 4);
    AddBox(frame, wall, new Vector3(6.4f, 0, 3), GetColor(0xD8CDB8, Opacity));
    AddSmoke(frame, time);
  }

  /// <summary>Adds boards over the water, and the posts that hold them.</summary>
  private void AddPier(RenderFrame frame) {
    const int PARTS = 5;
    for (var part = 0; part < PARTS; part++) {
      var x = -6.2f + part * 1.1f;
      for (var side = -1; side <= 1; side += 2)
        AddBox(frame, new Vector3(0.16f, 2.1f, 0.16f), new Vector3(x + 0.4f, -1.8f, -1 + side * 0.55f), 0x4C3220);

      for (var board = 0; board < 3; board++)
        AddBox(frame, new Vector3(0.33f, 0.08f, 1.3f), new Vector3(x + board * 0.36f, 0.2f, -1), WOOD);
    }
  }

  /// <summary>Adds smoke that goes up from the pier, over the water.</summary>
  private void AddSmoke(RenderFrame frame, float time) {
    const int PUFFS = 8;
    for (var puff = 0; puff < PUFFS; puff++) {
      var age = (puff / (float)PUFFS + time * 0.2f) % 1;
      var drift = 0.4f * MathF.Sin(puff * 2.4f + time);
      var place = new Vector3(-1.6f + age * 1.6f + drift, 0.4f + age * 2.2f, -1);
      var color = new Vector4(0.55f, 0.55f, 0.6f, 0.8f * (1 - age));
      frame.AddBillboard(new Billboard(place, new Vector2(0.8f + age * 1.6f), color) {
        Image = _images.Puff, Lighting = BillboardLighting.Full
      });
    }
  }

  /// <summary>Adds the river, whose parts are the same water.</summary>
  private void AddRiver(RenderFrame frame) {
    frame.AddInstance(_meshes.Valley, new MeshInstance(Matrix4x4.Identity, Vector4.One));
    var (slope, fall, pool) = River;
    AddLiquid(frame, _meshes.Slope, Matrix4x4.Identity, slope);
    AddLiquid(frame, _meshes.Fall, Matrix4x4.Identity, fall);
    AddLiquid(frame, _meshes.Pool, Matrix4x4.Identity, pool);
    _spray.Extract(frame, _images.Puff);
    foreach (var place in _riverReeds) AddImage(frame, _images.Reeds, GetRiverPlace(place.X, place.Y));

    AddImage(frame, _images.Bird, GetRiverPlace(-2.9f, 3));
    foreach (var rock in _rocks) {
      var shape = Matrix4x4.CreateScale(rock.Z, 1.3f, rock.Z * 0.8f) *
                  Matrix4x4.CreateFromYawPitchRoll(rock.X, 0.15f, 0.1f);
      AddBox(frame, shape, GetRiverPlace(rock.X, rock.Y) - new Vector3(0, 0.3f, 0), GetColor(ROCK));
    }
  }

  private static Vector3 GetRiverPlace(float x, float z)
    => new(x, RiverShapes.GetHeight(x, z), z);

  /// <summary>Adds the tanks, with something that stands and something that goes from the bottom to the air in each.</summary>
  private void AddMaterials(RenderFrame frame) {
    const int COLUMNS = 3;
    const float STEP = TANK_SIDE + 0.2f;
    const float WALL = 0.4f;
    const uint STONE = 0x8C8A94;
    AddBox(frame, new Vector3(Shapes.GROUND_SIDE, 0.2f, Shapes.GROUND_SIDE), new Vector3(0, FLOOR - 0.2f, 0), 0xC9B48A);
    for (var line = -2; line <= 2; line += 2)
      AddBox(frame, new Vector3(STEP * COLUMNS + WALL, 1.15f, WALL), new Vector3(0, FLOOR, line * STEP / 2), STONE);

    for (var line = -3; line <= 3; line += 2)
      AddBox(frame, new Vector3(WALL, 1.14f, STEP * 2), new Vector3(line * STEP / 2, FLOOR, 0), STONE);

    var board = Matrix4x4.CreateScale(2.4f, 0.12f, 0.8f) * Matrix4x4.CreateRotationZ(0.5f);
    for (var index = 0; index < _materials.Length; index++) {
      var (row, column) = Math.DivRem(index, COLUMNS);
      var middle = new Vector3((column - 1) * STEP, 0, (row - 0.5f) * STEP);
      AddLiquid(frame, index == _materials.Length - 1 ? _meshes.Crust : _meshes.Tank,
        Matrix4x4.CreateTranslation(middle), _materials[index]);
      AddImage(frame, _images.Bird, middle + new Vector3(-0.7f, FLOOR, -0.5f));
      AddBox(frame, board, middle + new Vector3(0.5f, -0.35f, 0.7f), GetColor(0xA9743F));
    }
  }

  private void AddOverlap(RenderFrame frame, float time) {
    AddBox(frame, new Vector3(Shapes.GROUND_SIDE, 0.2f, Shapes.GROUND_SIDE), new Vector3(0, FLOOR - 0.2f, 0), 0xC9B48A);
    // What shows how much liquid is over it.
    for (var bar = -3; bar <= 3; bar++)
      AddBox(frame, new Vector3(0.4f, 0.6f, 13), new Vector3(bar * 2, FLOOR, 0), WOOD);

    // They cross, and the line where they do moves.
    AddSquare(frame, new Vector3(-3.4f, 0, 3.2f), 5, _blue);
    AddSquare(frame, new Vector3(-3.4f, 0.05f, 3.2f), 4, _green, 0.2f * MathF.Sin(time * 0.5f + 1));
    // The same plane. The first one is always over the other.
    AddSquare(frame, new Vector3(2.4f, 0, 3), 4, _blue);
    AddSquare(frame, new Vector3(4.2f, 0, 4.2f), 4, _green);
    // They share an edge, which cannot be seen.
    AddSquare(frame, new Vector3(-5.4f, 0, -3.2f), 3, _blue);
    AddSquare(frame, new Vector3(-2.4f, 0, -3.2f), 3, _blue);
    // One over the other. Only the closest one is seen.
    AddSquare(frame, new Vector3(3.6f, 0, -3.2f), 5, _mud);
    AddSquare(frame, new Vector3(3.6f, 0.8f, -3.2f), 2.6f, _blue);
  }

  private void AddSquare(RenderFrame frame, Vector3 place, float side, in Liquid liquid, float tilt = 0)
    => AddLiquid(frame, _meshes.Square, Matrix4x4.CreateScale(side, 1, side) * Matrix4x4.CreateRotationZ(tilt) *
                                        Matrix4x4.CreateTranslation(place), liquid);

  private void AddLiquid(RenderFrame frame, MeshId mesh, in Matrix4x4 world, in Liquid liquid) {
    if (HasLiquids) { frame.AddLiquid(mesh, world, liquid); }
  }

  private void AddBox(RenderFrame frame, Vector3 size, Vector3 place, uint color)
    => AddBox(frame, Matrix4x4.CreateScale(size), place, GetColor(color));

  private void AddBox(RenderFrame frame, in Matrix4x4 shape, Vector3 place, Vector4 color)
    => frame.AddInstance(_meshes.Box, new MeshInstance(shape * Matrix4x4.CreateTranslation(place), color));

  /// <summary>Adds an image that stands on the bottom of the pond, with a mask.</summary>
  private static void AddImage(RenderFrame frame, ImageId image, Vector2 place)
    => AddImage(frame, image, new Vector3(place.X, Shapes.GetHeight(place.X, place.Y), place.Y));

  private static void AddImage(RenderFrame frame, ImageId image, Vector3 place)
    => frame.AddBillboard(new Billboard(place, new Vector2(12, 16) / PIXELS, Vector4.One) {
      Image = image, Pivot = new Vector2(0.5f, 0), Facing = BillboardFacing.Upright, Cutoff = 0.5f, CastsShadow = true,
      Lighting = BillboardLighting.Full
    });
}
