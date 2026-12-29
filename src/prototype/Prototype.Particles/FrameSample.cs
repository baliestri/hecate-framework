// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;
using Sylphie.Graphics;

namespace Prototype.Particles;

/// <summary>What one frame cost, with every part of the work by itself.</summary>
[StructLayout(LayoutKind.Auto)]
public readonly record struct FrameSample {
  /// <summary>Time to update the emitters.</summary>
  public TimeSpan Simulation { get; init; }

  /// <summary>Time to copy the particles to the frame.</summary>
  public TimeSpan Extraction { get; init; }

  /// <summary>Time to update the panel and to draw it on the canvas.</summary>
  public TimeSpan Interface { get; init; }

  /// <summary>Time from the start of the frame to the start of the next one.</summary>
  public TimeSpan Frame { get; init; }

  /// <summary>Managed memory that the emitters, the scene, and the renderer took, in bytes.</summary>
  public long Allocated { get; init; }

  /// <summary>Managed memory that the whole frame took, with the input and the panel, in bytes.</summary>
  public long TotalAllocated { get; init; }

  /// <summary>Particles alive.</summary>
  public int Alive { get; init; }

  /// <summary>What the renderer did.</summary>
  public RenderStatistics Statistics { get; init; }
}
