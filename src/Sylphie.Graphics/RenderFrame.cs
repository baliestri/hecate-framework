// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Everything the renderer needs for one frame. Reused between frames.</summary>
public sealed class RenderFrame {
  /// <summary>Number of point lights that a frame can have.</summary>
  public const int MAXIMUM_LIGHTS = 256;

  /// <summary>Number of patches of air that a frame can have.</summary>
  public const int MAXIMUM_AIR_PATCHES = 8;

  private readonly List<AirPatch> _airPatches = [];
  private readonly List<Billboard> _billboards = [];
  private readonly InstanceGroups _instances = new();
  private readonly List<PointLight> _lights = [];
  private readonly List<LiquidInstance> _liquids = [];
  private readonly List<OverlayQuad> _overlay = [];
  private readonly List<OverlayCut> _overlayCuts = [];

  /// <summary>Matrix that takes points from the world to the camera.</summary>
  public Matrix4x4 View { get; set; } = Matrix4x4.Identity;

  /// <summary>Matrix that takes points from the camera to the screen.</summary>
  public Matrix4x4 Projection { get; set; } = Matrix4x4.Identity;

  /// <summary>Size at which the scene and its effects are drawn. The overlay always has the one of the window.</summary>
  public SceneResolution Resolution { get; set; }

  /// <summary>
  ///   Seconds that move the liquids, which start again every 64. It can be the time since the game started, however long,
  ///   and stays the same while the game is paused.
  /// </summary>
  /// <exception cref="ArgumentOutOfRangeException">It is not finite.</exception>
  public double Time {
    get;
    set
      => field = double.IsFinite(value)
        ? value
        : throw new ArgumentOutOfRangeException(nameof(value), value, "The time is finite.");
  }

  /// <summary>Unit vector from the scene to the sun.</summary>
  public Vector3 SunDirection { get; set; } = Vector3.Normalize(new Vector3(0.35f, 0.85f, 0.4f));

  /// <summary>Linear color of the sun.</summary>
  public Vector3 SunColor { get; set; } = new(1.6f, 1.25f, 0.9f);

  /// <summary>Linear color of the light that reaches surfaces turned up.</summary>
  public Vector3 AmbientSky { get; set; } = new(0.42f, 0.44f, 0.58f);

  /// <summary>Linear color of the light that reaches surfaces turned down.</summary>
  public Vector3 AmbientGround { get; set; } = new(0.3f, 0.21f, 0.16f);

  /// <summary>How much darker the places are that little light reaches.</summary>
  /// <exception cref="ArgumentOutOfRangeException">A value is negative or is not finite.</exception>
  public AmbientOcclusion AmbientOcclusion {
    get;
    set
    {
      VerifyAmount(value.Radius, nameof(value));
      VerifyAmount(value.Strength, nameof(value));
      field = value;
    }
  } = AmbientOcclusion.Default;

  /// <summary>Glow around what is bright.</summary>
  /// <exception cref="ArgumentOutOfRangeException">A value is negative or is not finite.</exception>
  public Bloom Bloom {
    get;
    set
    {
      VerifyAmount(value.Threshold, nameof(value));
      VerifyAmount(value.Strength, nameof(value));
      field = value;
    }
  } = Bloom.Default;

  /// <summary>Color that covers what is far.</summary>
  /// <exception cref="ArgumentOutOfRangeException">
  ///   The start is not finite, or another value is negative or is not finite.
  /// </exception>
  public Fog Fog {
    get;
    set
    {
      VerifyAmount(value.Color.X, nameof(value));
      VerifyAmount(value.Color.Y, nameof(value));
      VerifyAmount(value.Color.Z, nameof(value));
      VerifyAmount(value.Density, nameof(value));
      if (!float.IsFinite(value.Start)) {
        throw new ArgumentOutOfRangeException(nameof(value), value.Start, "The start of the fog is finite.");
      }

      field = value;
    }
  }

  /// <summary>Air that shows the light that crosses it.</summary>
  /// <exception cref="ArgumentOutOfRangeException">
  ///   A height is not finite, or the top is below the bottom, or another value is negative or is not finite.
  /// </exception>
  public Air Air {
    get;
    set
    {
      VerifyAmount(value.Color.X, nameof(value));
      VerifyAmount(value.Color.Y, nameof(value));
      VerifyAmount(value.Color.Z, nameof(value));
      VerifyAmount(value.Density, nameof(value));
      // NaN is not above anything.
      if (!float.IsFinite(value.Bottom) ||
          !float.IsFinite(value.Top) ||
          value.Top < value.Bottom) {
        throw new ArgumentOutOfRangeException(nameof(value), value.Top,
          "The heights of the air are finite, and the top is not below the bottom.");
      }

      field = value;
    }
  }

  /// <summary>Blur of what is closer or farther than what matters.</summary>
  /// <exception cref="ArgumentOutOfRangeException">
  ///   A value is negative or is not finite, or there is no shape with that number of sides.
  /// </exception>
  public DepthOfField DepthOfField {
    get;
    set
    {
      VerifyAmount(value.Distance, nameof(value));
      VerifyAmount(value.Range, nameof(value));
      VerifyAmount(value.Strength, nameof(value));
      VerifyRange(value.Shape.Rotation, float.MinValue, float.MaxValue, nameof(value));
      if (!value.Shape.IsDisc) {
        VerifyRange(value.Shape.Sides, BlurShape.LEAST_SIDES, BlurShape.GREATEST_SIDES, nameof(value));
      }

      field = value;
    }
  }

  /// <summary>Changes of the colors of the whole scene, but not of the overlay.</summary>
  /// <exception cref="ArgumentOutOfRangeException">A value is out of the limits that it has.</exception>
  public ColorGrading ColorGrading {
    get;
    set
    {
      VerifyRange(value.Exposure, -ColorGrading.GREATEST_EXPOSURE, ColorGrading.GREATEST_EXPOSURE, nameof(value));
      VerifyRange(value.Contrast, -1, 1, nameof(value));
      VerifyRange(value.Saturation, -1, 1, nameof(value));
      VerifyRange(value.Tint.X, 0, 1, nameof(value));
      VerifyRange(value.Tint.Y, 0, 1, nameof(value));
      VerifyRange(value.Tint.Z, 0, 1, nameof(value));
      VerifyRange(value.Tint.W, 0, 1, nameof(value));
      field = value;
    }
  }

  /// <summary>Tables that change the colors of the finished scene, but not of the overlay.</summary>
  /// <exception cref="ArgumentOutOfRangeException">A value is not from 0 to 1.</exception>
  /// <exception cref="ArgumentException">It blends with a next table, and there is none.</exception>
  public ColorLookup ColorLookup {
    get;
    set
    {
      VerifyRange(value.Amount, 0, 1, nameof(value));
      VerifyRange(value.Blend, 0, 1, nameof(value));
      if (value is { Next: null, Blend: > 0 }) {
        throw new ArgumentException("There is no next color table to blend with.", nameof(value));
      }

      field = value;
    }
  }

  /// <summary>Point lights of this frame.</summary>
  public IReadOnlyList<PointLight> Lights => _lights;

  /// <summary>Same as <see cref="Lights" />, for the renderer.</summary>
  internal ReadOnlySpan<PointLight> LightSpan => CollectionsMarshal.AsSpan(_lights);

  /// <summary>Meshes with at least one instance in this frame, in a stable order.</summary>
  public IReadOnlyList<MeshId> Meshes => _instances.Meshes;

  /// <summary>Same as <see cref="Meshes" />, for the renderer.</summary>
  internal ReadOnlySpan<MeshId> MeshSpan => _instances.MeshSpan;

  /// <summary>Number of meshes that take memory in this frame.</summary>
  internal int KnownMeshes => _instances.KnownMeshes;

  /// <summary>Copies of meshes that only cast shadows.</summary>
  internal InstanceGroups Casters { get; } = new();

  /// <summary>Rectangles in the scene, in the order in which they were added.</summary>
  public ReadOnlySpan<Billboard> Billboards => CollectionsMarshal.AsSpan(_billboards);

  /// <summary>Patches of air of this frame, with the ones that are off.</summary>
  public ReadOnlySpan<AirPatch> AirPatches => CollectionsMarshal.AsSpan(_airPatches);

  /// <summary>Whether a patch of air is on.</summary>
  internal bool HasAirPatches {
    get
    {
      foreach (ref readonly var patch in AirPatches)
        if (patch.IsEnabled) { return true; }

      return false;
    }
  }

  /// <summary>Whether there is any air, everywhere or in patches.</summary>
  internal bool HasAir => Air.IsEnabled || HasAirPatches;

  /// <summary>Liquids of this frame, in the order in which they were added.</summary>
  internal ReadOnlySpan<LiquidInstance> Liquids => CollectionsMarshal.AsSpan(_liquids);

  /// <summary>Rectangles drawn over the scene, from back to front.</summary>
  public ReadOnlySpan<OverlayQuad> Overlay => CollectionsMarshal.AsSpan(_overlay);

  /// <summary>Cuts that the rectangles of the overlay use.</summary>
  internal ReadOnlySpan<OverlayCut> OverlayCuts => CollectionsMarshal.AsSpan(_overlayCuts);

  /// <summary>Returns the instances of a mesh in this frame.</summary>
  public ReadOnlySpan<MeshInstance> GetInstances(MeshId mesh)
    => _instances[mesh];

  /// <summary>Draws one more copy of a mesh.</summary>
  public void AddInstance(MeshId mesh, in MeshInstance instance)
    => _instances.Add(mesh, instance);

  /// <summary>
  ///   Adds a copy of a mesh that only casts its shadow, on the scene and on the light in the air. Nothing else sees it,
  ///   so it can be in front of the camera, and its height does not make the shadows softer.
  /// </summary>
  /// <param name="mesh">Shape of the shadow. The holes of its mask let the sun through.</param>
  /// <param name="world">Matrix that takes points from the mesh to the world.</param>
  public void AddCaster(MeshId mesh, in Matrix4x4 world)
    => Casters.Add(mesh, new MeshInstance(world, Vector4.One));

  /// <summary>Adds a point light.</summary>
  /// <exception cref="InvalidOperationException">The frame already has <see cref="MAXIMUM_LIGHTS" />.</exception>
  public void AddLight(in PointLight light) {
    if (_lights.Count == MAXIMUM_LIGHTS) {
      throw new InvalidOperationException($"A frame supports at most {MAXIMUM_LIGHTS} point lights.");
    }

    _lights.Add(light);
  }

  /// <summary>
  ///   Adds air in one place, such as for a beam of light in front of a door. It adds to the <see cref="Air" />, which can
  ///   be off.
  /// </summary>
  /// <exception cref="ArgumentException">
  ///   The position is not finite, a radius is not above zero, or the color or the density is negative or not finite.
  /// </exception>
  /// <exception cref="InvalidOperationException">The frame already has <see cref="MAXIMUM_AIR_PATCHES" />.</exception>
  public void AddAirPatch(in AirPatch patch) {
    if (!float.IsFinite(patch.Position.X + patch.Position.Y + patch.Position.Z)) {
      throw new ArgumentException("The position of a patch of air is finite.", nameof(patch));
    }

    if (patch.Radius is not {
          X: > 0 and < float.PositiveInfinity, Y: > 0 and < float.PositiveInfinity, Z: > 0 and < float.PositiveInfinity
        }) {
      throw new ArgumentException("The radius of a patch of air is finite and above 0 on each axis.", nameof(patch));
    }

    if (patch.Color is not {
          X: >= 0 and < float.PositiveInfinity,
          Y: >= 0 and < float.PositiveInfinity,
          Z: >= 0 and < float.PositiveInfinity
        } ||
        patch.Density is not (>= 0 and < float.PositiveInfinity)) {
      throw new ArgumentException("The color and the density of a patch of air are finite and not negative.",
        nameof(patch));
    }

    if (_airPatches.Count == MAXIMUM_AIR_PATCHES) {
      throw new InvalidOperationException($"A frame supports at most {MAXIMUM_AIR_PATCHES} patches of air.");
    }

    _airPatches.Add(patch);
  }

  /// <summary>
  ///   Adds a rectangle to the scene. Unless it has a mask and is opaque, it is drawn with what is transparent, from the
  ///   farthest to the closest.
  /// </summary>
  /// <exception cref="ArgumentException">
  ///   The mask is not from zero to one, or is of a rectangle that adds its color, or there is a shadow without a mask,
  ///   or the orientation of a fixed one is not a turn.
  /// </exception>
  public void AddBillboard(in Billboard billboard) {
    if (billboard.Cutoff is not (>= 0 and <= 1)) {
      throw new ArgumentException("The cutoff of a billboard goes from 0 to 1.", nameof(billboard));
    }

    if (billboard is { Cutoff: > 0, IsAdditive: true }) {
      throw new ArgumentException("A billboard with a mask is solid, so it cannot add its color.", nameof(billboard));
    }

    if (billboard is { Cutoff: 0, CastsShadow: true }) {
      throw new ArgumentException("A billboard needs a mask to cast a shadow.", nameof(billboard));
    }

    if (billboard.Facing is BillboardFacing.Fixed &&
        billboard.Orientation.LengthSquared() is not (> 0 and < float.PositiveInfinity)) {
      throw new ArgumentException("The orientation of a fixed billboard is not a turn.", nameof(billboard));
    }

    _billboards.Add(billboard);
  }

  /// <summary>
  ///   Adds the surface of a liquid. It is drawn after what is solid and before what is transparent, and each pixel shows
  ///   only the closest one. It casts no shadow, and the ambient occlusion does not see it.
  /// </summary>
  /// <param name="mesh">Surface, which is only seen from its front.</param>
  /// <param name="world">Matrix that takes points from the mesh to the world.</param>
  /// <param name="liquid">How it looks.</param>
  /// <exception cref="ArgumentException">
  ///   The color is negative or not finite, or its W is not 1, or another value is out of what its property accepts.
  /// </exception>
  public void AddLiquid(MeshId mesh, in Matrix4x4 world, in Liquid liquid) {
    var color = liquid.Color;
    if (color is not {
          X: >= 0 and < float.PositiveInfinity,
          Y: >= 0 and < float.PositiveInfinity,
          Z: >= 0 and < float.PositiveInfinity
        }) {
      throw new ArgumentException("The color of a liquid is finite and not negative.", nameof(liquid));
    }

    if (color.W is not 1) {
      throw new ArgumentException("The W of the color of a liquid is 1. Its clarity shows what is behind it.",
        nameof(liquid));
    }

    if (liquid is not {
          Clarity: >= 0 and < float.PositiveInfinity,
          Foam: >= 0 and < float.PositiveInfinity,
          Shine: >= 0 and < float.PositiveInfinity,
          Emission: >= 0 and < float.PositiveInfinity,
          PixelsPerMeter: >= 0 and < float.PositiveInfinity,
          Thickness: >= 0 and < float.PositiveInfinity
        }) {
      throw new ArgumentException("The values of a liquid are finite and not negative.", nameof(liquid));
    }

    if (liquid is not { FoamRoughness: >= 0 and <= 1, Crests: >= 0 and <= 1, Ripples: >= 0 and <= 1 }) {
      throw new ArgumentException("The roughness, the crests, and the ripples of a liquid are from 0 to 1.",
        nameof(liquid));
    }

    if (!double.IsFinite(liquid.Shift)) {
      throw new ArgumentException("The shift of a liquid is finite.", nameof(liquid));
    }

    if (liquid.ImageSize is not (> 0 and < float.PositiveInfinity)) {
      throw new ArgumentException("The size of the image of a liquid is finite and above 0.", nameof(liquid));
    }

    _liquids.Add(new LiquidInstance(mesh, world, liquid));
  }

  /// <summary>Adds a rectangle over the previous ones.</summary>
  public void AddOverlay(in OverlayQuad quad)
    => _overlay.Add(quad);

  /// <summary>Adds a rectangle that is cut, slanted, or gray over the previous ones.</summary>
  /// <exception cref="InvalidOperationException">The frame has too many different cuts.</exception>
  public void AddOverlay(in OverlayQuad quad, in OverlayCut cut) {
    // What is inside the same element has the same cut.
    if (_overlayCuts.Count == 0 ||
        _overlayCuts[^1] != cut) {
      if (_overlayCuts.Count == ushort.MaxValue) {
        throw new InvalidOperationException($"A frame has at most {ushort.MaxValue} different cuts in its overlay.");
      }

      _overlayCuts.Add(cut);
    }

    _overlay.Add(quad with { Cut = _overlayCuts.Count, Lean = MathF.Abs(cut.Slant) });
  }

  /// <summary>
  ///   Removes instances, what only casts shadows, billboards, liquids, lights, patches of air, and overlay, keeping their
  ///   memory. A mesh without instances since the previous call is forgotten.
  /// </summary>
  public void Clear() {
    _airPatches.Clear();
    _billboards.Clear();
    _lights.Clear();
    _liquids.Clear();
    _instances.Clear();
    Casters.Clear();
    _overlay.Clear();
    _overlayCuts.Clear();
  }

  private static void VerifyAmount(float amount, string name) {
    if (amount is not (>= 0 and < float.PositiveInfinity)) {
      throw new ArgumentOutOfRangeException(name, amount, "The values of an effect are finite and not negative.");
    }
  }

  private static void VerifyRange(float amount, float least, float most, string name) {
    // NaN is not in any range.
    if (!(amount >= least && amount <= most)) {
      throw new ArgumentOutOfRangeException(name, amount,
        string.Create(CultureInfo.InvariantCulture, $"This value of an effect goes from {least} to {most}."));
    }
  }
}
