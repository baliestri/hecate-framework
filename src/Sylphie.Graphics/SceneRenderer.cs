// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using SDL;
using Sylphie.Assets;
using Sylphie.Platform;

namespace Sylphie.Graphics;

/// <summary>Draws a <see cref="RenderFrame" /> to the window of a device.</summary>
public sealed unsafe partial class SceneRenderer : IDisposable {
  private const uint SHADOW_SIZE = 2048;
  private readonly static Vector4 _settings = new(0.6f, 1.3f, 1.1f, 0.35f);
  private readonly GpuDevice _device;
  private readonly InstanceBuffer _instances;
  private readonly MeshStore _meshes;
  private readonly OverlayPass _overlay;
  private readonly RenderTargets _targets;
  private bool _isDisposed;
  private SDL_GPUSampler* _linear;
  private SDL_GPUSampler* _nearest;
  private GpuPipelines? _pipelines;
  private SDL_GPUTexture* _shadow;
  private SDL_GPUSampler* _shadowSampler;

  /// <summary>Prepares the renderer of a device.</summary>
  /// <param name="device">Device to draw with, which accepts one renderer.</param>
  /// <param name="shaderDirectory">Directory of the compiled shaders.</param>
  /// <exception cref="AssetException">A shader is missing or is not valid.</exception>
  public SceneRenderer(GpuDevice device, string shaderDirectory) {
    ArgumentNullException.ThrowIfNull(device);
    ArgumentException.ThrowIfNullOrWhiteSpace(shaderDirectory);
    _device = device;
    _instances = new InstanceBuffer(device);
    _meshes = new MeshStore(device);
    _overlay = new OverlayPass(device);
    _targets = new RenderTargets(device);
    _device.AttachRenderer();
    try {
      _pipelines = new GpuPipelines(device, shaderDirectory);
      _linear = device.CreateSampler(SDL_GPUFilter.SDL_GPU_FILTER_LINEAR);
      _nearest = device.CreateSampler(SDL_GPUFilter.SDL_GPU_FILTER_NEAREST);
      _shadowSampler = device.CreateSampler(SDL_GPUFilter.SDL_GPU_FILTER_LINEAR, true);
      _shadow = device.CreateTexture(SHADOW_SIZE, SHADOW_SIZE, GpuPipelines.DEPTH_FORMAT,
        SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_DEPTH_STENCIL_TARGET |
        SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_SAMPLER);
    }
    catch {
      Dispose();
      throw;
    }
  }

  /// <inheritdoc />
  public void Dispose() {
    _device.Verify();
    if (_isDisposed) { return; }

    _ = SDL3.SDL_WaitForGPUIdle(_device.Handle);
    _instances.Dispose();
    _meshes.Dispose();
    _overlay.Dispose();
    _targets.Dispose();
    _pipelines?.Dispose();
    _pipelines = null;
    ReleaseTexture(ref _shadow);
    ReleaseSampler(ref _linear);
    ReleaseSampler(ref _nearest);
    ReleaseSampler(ref _shadowSampler);
    _device.DetachRenderer();
    _isDisposed = true;
  }

  /// <summary>Sends a mesh to the GPU, where it stays until the renderer is disposed.</summary>
  public MeshId AddMesh(MeshData mesh) {
    ArgumentNullException.ThrowIfNull(mesh);
    ObjectDisposedException.ThrowIf(_isDisposed, this);
    return _meshes.Add(mesh);
  }

  /// <summary>Sets the image used by the overlay of every frame, with one byte of coverage per pixel.</summary>
  public void SetOverlayImage(int width, int height, ReadOnlySpan<byte> pixels) {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
    ArgumentOutOfRangeException.ThrowIfNotEqual(pixels.Length, width * height, nameof(pixels));
    ObjectDisposedException.ThrowIf(_isDisposed, this);
    _overlay.SetImage(width, height, pixels);
  }

  /// <summary>Draws and presents a frame. Returns false when the window has nothing to show, such as when minimized.</summary>
  public bool Render(RenderFrame frame) {
    ArgumentNullException.ThrowIfNull(frame);
    ObjectDisposedException.ThrowIf(_isDisposed, this);
    if (_device.IsMinimized) { return false; }

    var command = _device.AcquireCommand();
    SDL_GPUTexture* texture = null;
    try {
      uint width, height;
      if (!SDL3.SDL_WaitAndAcquireGPUSwapchainTexture(command, _device.Window, &texture, &width, &height)) {
        throw SdlException.FromLastError("SDL_WaitAndAcquireGPUSwapchainTexture");
      }

      if (texture is not null) { Record(command, frame, texture, width, height, false); }
    }
    catch {
      // SDL forbids cancelling a command that already owns a swapchain texture. The original error matters more.
      _ = texture is not null ? SDL3.SDL_SubmitGPUCommandBuffer(command) : SDL3.SDL_CancelGPUCommandBuffer(command);
      throw;
    }

    GpuDevice.Submit(command);
    return texture is not null;
  }

  /// <summary>Draws a frame outside the window and saves it as a PNG file.</summary>
  public void Capture(RenderFrame frame, int width, int height, string path) {
    ArgumentNullException.ThrowIfNull(frame);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
    ArgumentException.ThrowIfNullOrWhiteSpace(path);
    ObjectDisposedException.ThrowIf(_isDisposed, this);
    using var capture = new FrameCapture(_device, (uint)width, (uint)height);
    var command = _device.AcquireCommand();
    try {
      Record(command, frame, capture.Texture, (uint)width, (uint)height, true);
      capture.Download(command);
    }
    catch {
      _ = SDL3.SDL_CancelGPUCommandBuffer(command);
      throw;
    }

    capture.SubmitAndSave(command, path);
  }

  private void ReleaseTexture(ref SDL_GPUTexture* texture) {
    if (texture is not null) { SDL3.SDL_ReleaseGPUTexture(_device.Handle, texture); }

    texture = null;
  }

  private void ReleaseSampler(ref SDL_GPUSampler* sampler) {
    if (sampler is not null) { SDL3.SDL_ReleaseGPUSampler(_device.Handle, sampler); }

    sampler = null;
  }
}
