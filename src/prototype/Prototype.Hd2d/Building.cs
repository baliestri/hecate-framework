// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Collections.Immutable;
using System.Numerics;

namespace Prototype.Hd2d;

/// <summary>Something large that vanishes, almost completely, while it hides the character.</summary>
/// <param name="Model">What it is.</param>
/// <param name="Place">Center of it, on the ground.</param>
/// <param name="Volumes">Parts that can hide someone.</param>
/// <param name="Obstacles">Parts that stop who walks.</param>
public sealed record Building(
  Model Model,
  Vector3 Place,
  ImmutableArray<Volume> Volumes,
  ImmutableArray<Obstacle> Obstacles
) {
  /// <summary>Whether it is one of the three houses.</summary>
  public bool IsHouse => Model is Model.Cottage or Model.Workshop or Model.Herbalist;
}
