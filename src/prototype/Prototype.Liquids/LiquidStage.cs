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

  private const float FLOOR = -0.9f;
  private const float PIXELS = 12; // For each meter of an image.
  private const uint WOOD = 0x6E4A2C;

  private readonly static Liquid _water = new(LinearColor.FromRgb(0x1B8A86)) { Clarity = 0.55f };
  private readonly static Liquid _blue = new(LinearColor.FromRgb(0x2060C0)) { Clarity = 1.2f };
  private readonly static Liquid _green = new(LinearColor.FromRgb(0x30B060)) { Clarity = 1.2f };
  private readonly static Liquid _mud = new(LinearColor.FromRgb(0x6B4A2E));

  private readonly static Vector2[] _reeds = [
    new(-4.6f, 2.8f), new(-4.1f, 3.4f), new(-5, 2.1f), new(4.9f, -2.5f), new(5.3f, -1.9f), new(4.4f, -3.1f)
  ];

  private readonly static Vector2[] _birds = [new(2.3f, -1.1f), new(-1.8f, 3.4f), new(-3.4f, -3.6f)];
  private readonly ImageId _bird;
  private readonly MeshId _box;
  private readonly MeshId _ground;
  private readonly LiquidPreset _preset;
  private readonly ImageId _puff;
  private readonly ImageId _reed;
  private readonly MeshId _surface;

  /// <summary>Creates what a preset shows.</summary>
  /// <param name="meshes">
  ///   The meshes of <see cref="Shapes.CreateGround" />, <see cref="Shapes.CreateSurface" />, and
  ///   <see cref="Shapes.CreateBox" />, in this order.
  /// </param>
  /// <param name="images">
  ///   The images of <see cref="Shapes.CreateBird" />, <see cref="Shapes.CreateReeds" />, and
  ///   <see cref="Shapes.CreatePuff" />, in this order.
  /// </param>
  /// <param name="preset">What to show.</param>
  public LiquidStage(IReadOnlyList<MeshId> meshes, IReadOnlyList<ImageId> images, LiquidPreset preset) {
    ArgumentNullException.ThrowIfNull(meshes);
    ArgumentNullException.ThrowIfNull(images);
    if (meshes.Count != 3) { throw new ArgumentException("The showcase has three meshes.", nameof(meshes)); }

    if (images.Count != 3) { throw new ArgumentException("The showcase has three images.", nameof(images)); }

    (_ground, _surface, _box) = (meshes[0], meshes[1], meshes[2]);
    (_bird, _reed, _puff) = (images[0], images[1], images[2]);
    _preset = preset;
  }

  /// <summary>Whether the liquids are there.</summary>
  public bool HasLiquids { get; set; } = true;

  /// <summary>Opacity of the wall in front of the water, and of the crates.</summary>
  public float Opacity { get; set; } = 1;

  /// <summary>Clarity of everything that is not mud, or null for the one of each water.</summary>
  public float? Clarity { get; init; }

  /// <summary>Effects that also change the color of the liquids.</summary>
  public LiquidEffects Effects { get; set; }

  /// <summary>Whether corners are darker.</summary>
  public bool HasOcclusion { get; set; } = true;

  /// <summary>Adds the scene to the frame, which the caller clears and gives a camera.</summary>
  /// <param name="frame">Frame to add it to.</param>
  /// <param name="camera">Camera that sees it.</param>
  /// <param name="time">Seconds since the start.</param>
  public void Fill(RenderFrame frame, ICamera camera, float time) {
    ArgumentNullException.ThrowIfNull(frame);
    ArgumentNullException.ThrowIfNull(camera);
    frame.SunDirection = Vector3.Normalize(new Vector3(-0.35f, 0.9f, 0.65f));
    frame.SunColor = new Vector3(0.96f, 0.85f, 0.68f);
    frame.AmbientSky = new Vector3(0.34f, 0.37f, 0.46f);
    frame.AmbientGround = new Vector3(0.22f, 0.19f, 0.16f);
    frame.AmbientOcclusion = HasOcclusion ? AmbientOcclusion.Default : AmbientOcclusion.Disabled;
    frame.Air = (Effects & LiquidEffects.Air) is not LiquidEffects.None
      ? new Air(Vector3.One, 0.03f, FLOOR, 4)
      : Air.Disabled;
    frame.DepthOfField = (Effects & LiquidEffects.Focus) is not LiquidEffects.None
      ? new DepthOfField(camera.Distance, 1.5f, 0.3f)
      : DepthOfField.Disabled;
    if (_preset is LiquidPreset.Pond) { AddPond(frame, time); }
    else { AddOverlap(frame, time); }
  }

  private static Vector4 GetColor(uint rgb, float opacity = 1)
    => LinearColor.FromRgb(rgb) with { W = opacity };

  private void AddPond(RenderFrame frame, float time) {
    frame.AddInstance(_ground, new MeshInstance(Matrix4x4.Identity, Vector4.One));
    AddLiquid(frame, Matrix4x4.CreateScale(17, 1, 17) * Matrix4x4.CreateTranslation(0, LEVEL, 0), _water);
    foreach (var place in _reeds) AddImage(frame, _reed, place);

    foreach (var place in _birds) AddImage(frame, _bird, place);

    AddPier(frame);
    // One floats, and the other is on the bottom.
    var crate = GetColor(0xA9743F, Opacity);
    frame.AddInstance(_box, new MeshInstance(Matrix4x4.CreateTranslation(0, -0.5f, 0) *
                                             Matrix4x4.CreateFromYawPitchRoll(0.4f, 0.12f * MathF.Sin(time), 0.2f) *
                                             Matrix4x4.CreateTranslation(1.2f, LEVEL + 0.1f, 2.7f), crate));
    frame.AddInstance(_box, new MeshInstance(Matrix4x4.CreateRotationY(0.9f) *
                                             Matrix4x4.CreateTranslation(-0.6f, Shapes.GetHeight(-0.6f, 0.9f), 0.9f),
      crate));
    // In front of the water, so what is behind it when it vanishes is a liquid.
    frame.AddInstance(_box, new MeshInstance(Matrix4x4.CreateScale(3.4f, 1.8f, 0.3f) *
                                             Matrix4x4.CreateRotationY(MathF.PI / 4) *
                                             Matrix4x4.CreateTranslation(6.4f, 0, 3), GetColor(0xD8CDB8, Opacity)));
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
      frame.AddBillboard(new Billboard(new Vector3(-1.6f + age * 1.6f + drift, 0.4f + age * 2.2f, -1),
        new Vector2(0.8f + age * 1.6f), new Vector4(0.55f, 0.55f, 0.6f, 0.8f * (1 - age))) { Image = _puff });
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
    => AddLiquid(frame, Matrix4x4.CreateScale(side, 1, side) * Matrix4x4.CreateRotationZ(tilt) *
                        Matrix4x4.CreateTranslation(place), liquid);

  private void AddLiquid(RenderFrame frame, in Matrix4x4 world, Liquid liquid) {
    if (!HasLiquids) { return; }

    // What nothing can be seen through stays so.
    if (Clarity is { } clarity &&
        liquid.Clarity > 0) { liquid = liquid with { Clarity = clarity }; }

    frame.AddLiquid(_surface, world, liquid);
  }

  private void AddBox(RenderFrame frame, Vector3 size, Vector3 place, uint color)
    => frame.AddInstance(_box,
      new MeshInstance(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(place), GetColor(color)));

  /// <summary>Adds an image that stands on the bottom, with a mask.</summary>
  private void AddImage(RenderFrame frame, ImageId image, Vector2 place)
    => frame.AddBillboard(new Billboard(new Vector3(place.X, Shapes.GetHeight(place.X, place.Y), place.Y),
      new Vector2(12, 16) / PIXELS, Vector4.One) {
      Image = image, Pivot = new Vector2(0.5f, 0), Facing = BillboardFacing.Upright, Cutoff = 0.5f, CastsShadow = true,
      Lighting = BillboardLighting.Full
    });
}
