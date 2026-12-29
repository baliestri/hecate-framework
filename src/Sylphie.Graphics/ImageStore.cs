// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;
using Sylphie.Assets;

namespace Sylphie.Graphics;

/// <summary>Keeps every image sent to the GPU for the scene.</summary>
internal sealed unsafe class ImageStore : IDisposable {
  private const SDL_GPUTextureFormat FORMAT = SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_R8G8B8A8_UNORM_SRGB;
  private readonly GpuDevice _device;
  private readonly ImageRegistry<GpuImage> _images = new();
  private SDL_GPUTexture* _white;

  internal ImageStore(GpuDevice device) {
    _device = device;
    _white = device.CreateImage(1, 1, [255, 255, 255, 255], FORMAT);
  }

  public void Dispose() {
    foreach (var image in _images.Values) Release(image.Texture);

    _images.Clear();
    if (_white is not null) { Release(_white); }

    _white = null;
  }

  internal ImageId Add(ImageData image, ImageFilter filter)
    => _images.Add(new GpuImage(_device.CreateImage((uint)image.Width, (uint)image.Height, SceneImage.Encode(image),
      FORMAT), filter));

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
