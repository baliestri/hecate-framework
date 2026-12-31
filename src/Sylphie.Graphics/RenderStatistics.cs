// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>What the renderer did to draw a frame, to measure a scene.</summary>
[StructLayout(LayoutKind.Auto)]
public record struct RenderStatistics {
  /// <summary>Draws of meshes: in the shadow map, in the depth that the occlusion reads, and in the scene.</summary>
  public int MeshDraws { get; internal set; }

  /// <summary>Draws of billboards, each one with all the neighbors in the order that share an image.</summary>
  public int BillboardDraws { get; internal set; }

  /// <summary>
  ///   Draws of the effects of the image, such as bloom, and what finds the light of the air. They do not depend on the
  ///   scene.
  /// </summary>
  public int EffectDraws { get; internal set; }

  /// <summary>Draws of the overlay.</summary>
  public int OverlayDraws { get; internal set; }

  /// <summary>How many times a pipeline was chosen.</summary>
  public int PipelineChanges { get; internal set; }

  /// <summary>How many times an image of billboards or of a mesh was chosen.</summary>
  public int ImageChanges { get; internal set; }

  /// <summary>Bytes of instances, billboards, lights, and overlay sent to the GPU.</summary>
  public long BytesSent { get; internal set; }

  /// <summary>
  ///   Time on the CPU to prepare the whole frame for the GPU, with <see cref="Ordering" /> in it. It does not have the
  ///   wait for the screen or for the GPU.
  /// </summary>
  public TimeSpan Recording { get; internal set; }

  /// <summary>Time on the CPU to separate what is transparent and to order it.</summary>
  public TimeSpan Ordering { get; internal set; }
}
