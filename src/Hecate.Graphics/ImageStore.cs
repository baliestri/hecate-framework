// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using SDL;

namespace Hecate.Graphics;

/// <summary>Keeps every image sent to the GPU for the scene.</summary>
internal sealed unsafe class ImageStore : IDisposable {
  private const SDL_GPUTextureFormat FORMAT = SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_R8G8B8A8_UNORM_SRGB;
  private readonly GpuDevice _device;
  private readonly ImageRegistry<GpuImage> _images = new();
  private SDL_GPUTexture* _white;

  internal ImageStore(GpuDevice device) {
    _device = device;
    SceneImage.Prepare();
    _white = device.CreateImage(1, 1, [255, 255, 255, 255], FORMAT);
  }

  public void Dispose() {
    foreach (var image in _images.Values) Release(image.Texture);

    _images.Clear();
    if (_white is not null) { Release(_white); }

    _white = null;
  }

  /// <param name="width">Width in pixels.</param>
  /// <param name="height">Height in pixels.</param>
  /// <param name="pixels">What <see cref="SceneImage" /> returned for the image.</param>
  /// <param name="filter">How it is stretched.</param>
  internal ImageId Add(int width, int height, byte[] pixels, ImageFilter filter)
    => _images.Add(new GpuImage(_device.CreateImage((uint)width, (uint)height, pixels, FORMAT), filter));

  internal bool Contains(ImageId image)
    => _images.Contains(image);

  /// <summary>Checks that the images of meshes can be used.</summary>
  /// <exception cref="ArgumentException">One of them was removed, or never existed.</exception>
  internal void Verify(ReadOnlySpan<MeshSurface> surfaces, string parameter) {
    foreach (ref readonly var surface in surfaces)
      if (surface.Image is { } image) { _images.Verify(image, parameter); }
  }

  /// <summary>Releases an image. SDL waits for the frames that still use it.</summary>
  internal void Remove(ImageId image)
    => Release(_images.Remove(image).Texture);

  internal void Verify(RenderFrame frame)
    => _images.Verify(frame);

  /// <summary>Returns an image, or a white one for a color alone.</summary>
  internal GpuImage Get(ImageId? image)
    => image is { } id ? _images[id] : new GpuImage(_white, ImageFilter.Linear);

  private void Release(SDL_GPUTexture* texture)
    => SDL3.SDL_ReleaseGPUTexture(_device.Handle, texture);
}
