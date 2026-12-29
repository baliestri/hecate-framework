// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;
using Sylphie.Graphics;

namespace Prototype.Images;

/// <summary>What one frame cost.</summary>
[StructLayout(LayoutKind.Auto)]
public readonly record struct FrameSample {
  /// <summary>Time to fill the frame with the scene.</summary>
  public TimeSpan Preparation { get; init; }

  /// <summary>Time from the start of the frame to the start of the next one.</summary>
  public TimeSpan Frame { get; init; }

  /// <summary>Managed memory that the scene and the renderer took, in bytes.</summary>
  public long Allocated { get; init; }

  /// <summary>Images in the frame.</summary>
  public int Images { get; init; }

  /// <summary>What the renderer did.</summary>
  public RenderStatistics Statistics { get; init; }
}
