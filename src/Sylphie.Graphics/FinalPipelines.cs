// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;

namespace Sylphie.Graphics;

/// <summary>
///   What takes the finished scene to a target with the colors of the screen. There is one group for the window, and
///   another for a captured image and a scene to stretch, which have the same format.
/// </summary>
internal sealed unsafe class FinalPipelines : IDisposable {
  private readonly GpuPipelines _factory;

  internal FinalPipelines(GpuPipelines factory, SDL_GPUTextureFormat format) {
    _factory = factory;
    try {
      Composite = factory.CreateFullscreen("Composite.frag", "PSComposite\0"u8, 2, format);
      GradedComposite = factory.CreateFullscreen("GradedComposite.frag", "PSGradedComposite\0"u8, 2, format);
      TabledComposite = factory.CreateFullscreen("TabledComposite.frag", "PSTabledComposite\0"u8, 4, format);
      Stretch = factory.CreateFullscreen("Stretch.frag", "PSStretch\0"u8, 1, format);
      Overlay = factory.CreateOverlay(format, false);
      CutOverlay = factory.CreateOverlay(format, true);
    }
    catch {
      Dispose();
      throw;
    }
  }

  internal SDL_GPUGraphicsPipeline* Composite { get; private set; }

  /// <summary>Same as <see cref="Composite" />, for a frame that changes the colors.</summary>
  internal SDL_GPUGraphicsPipeline* GradedComposite { get; private set; }

  /// <summary>Same as <see cref="GradedComposite" />, for a frame that also has color tables.</summary>
  internal SDL_GPUGraphicsPipeline* TabledComposite { get; private set; }

  /// <summary>Takes a scene with fewer pixels than the window to it.</summary>
  internal SDL_GPUGraphicsPipeline* Stretch { get; private set; }

  internal SDL_GPUGraphicsPipeline* Overlay { get; private set; }

  /// <summary>Overlay of a frame where something is cut, slanted, or gray.</summary>
  internal SDL_GPUGraphicsPipeline* CutOverlay { get; private set; }

  public void Dispose() {
    _factory.Release(Composite);
    _factory.Release(GradedComposite);
    _factory.Release(TabledComposite);
    _factory.Release(Stretch);
    _factory.Release(Overlay);
    _factory.Release(CutOverlay);
    Composite = GradedComposite = TabledComposite = Stretch = Overlay = CutOverlay = null;
  }
}
