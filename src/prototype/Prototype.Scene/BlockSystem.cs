// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Roxy.Entities;
using Sylphie.Core;
using Sylphie.Engine;

namespace Prototype.Scene;

/// <summary>Raises the blocks around the pointer, less the farther they are.</summary>
[System]
public readonly partial struct BlockSystem : ISystem {
  /// <summary>Meters that a block rises when the pointer is at its center.</summary>
  public const float HEIGHT = 0.5f;

  /// <summary>Distance from which a block does not rise, in meters.</summary>
  public const float REACH = 3;

  private const float RATE = 10;

  /// <summary>Moves one block toward the height that it should have.</summary>
  [SuppressMessage("ReSharper", "MemberCanBePrivate.Global",
    Justification = "Systems of Roxy declare Execute as public.")]
  public void Execute(ref Transform transform, ref Block block, [Input] in Touch touch) {
    var goal = touch.Ground is { } ground ? 1 - Easing.SmoothStep(0, REACH, Vector3.Distance(ground, block.Place)) : 0;
    block.Rise = Easing.Damp(block.Rise, goal, RATE, touch.Seconds);
    transform.World = Matrix4x4.CreateTranslation(block.Place + new Vector3(0, block.Rise * HEIGHT, 0));
  }
}
