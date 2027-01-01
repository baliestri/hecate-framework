// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Look of the surface of a liquid, such as water, mud, or lava.</summary>
/// <param name="Color">
///   Linear color that multiplies the ones of the mesh. Its W is 1, because <see cref="Clarity" /> is what lets things be
///   seen through it.
/// </param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct Liquid(Vector4 Color) {
  /// <summary>
  ///   Meters of liquid after which 37% of what is behind is still seen, or zero, which is the default, for a liquid that
  ///   hides everything.
  /// </summary>
  public float Clarity { get; init; }

  /// <summary>
  ///   Meters of depth that have foam where something touches the liquid, such as the shore. It needs a
  ///   <see cref="Clarity" /> above zero.
  /// </summary>
  public float Foam { get; init; }

  /// <summary>How irregular the foam of <see cref="Foam" /> is, from 0 to 1.</summary>
  public float FoamRoughness { get; init; }

  /// <summary>Foam away from what touches the liquid, from 0, for a calm one, to 1, for a turbulent one.</summary>
  public float Crests { get; init; }

  /// <summary>How much the surface moves the light, from 0, for a flat one, to 1.</summary>
  public float Ripples { get; init; }

  /// <summary>How much of the sun and of the lights is seen on the surface. With 1, it is that of water.</summary>
  public float Shine { get; init; }

  /// <summary>Light of its own, which multiplies its color, as the alpha of a vertex does.</summary>
  public float Emission { get; init; }

  /// <summary>Meters that the image of the mesh covers before it repeats.</summary>
  public float ImageSize { get; init; } = 1;

  /// <summary>
  ///   Squares that each meter is divided into, so that the foam and the ripples look like pixel art, or zero, which is
  ///   the default, for smooth ones.
  /// </summary>
  public float PixelsPerMeter { get; init; }
}
