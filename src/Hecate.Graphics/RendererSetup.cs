// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;

namespace Hecate.Graphics;

/// <summary>Creates a renderer little by little, so that the window can show that the game is loading.</summary>
/// <remarks>
///   Call <see cref="Advance" /> while it returns true, and then <see cref="Complete" />. Only the overlay of a frame can
///   be drawn until then. Disposing before <see cref="Complete" /> releases what was created.
/// </remarks>
public sealed class RendererSetup : IDisposable {
  private readonly SceneRenderer _renderer;
  private bool _isClosed;

  internal RendererSetup(SceneRenderer renderer)
    => _renderer = renderer;

  /// <summary>How much of the renderer exists, from 0 to 1.</summary>
  public float Progress => _renderer.Plan.Progress;

  /// <summary>Releases the renderer, unless <see cref="Complete" /> already returned it.</summary>
  public void Dispose() {
    if (_isClosed) { return; }

    _isClosed = true;
    _renderer.Dispose();
  }

  /// <summary>
  ///   Creates the next parts, until the time passes, and at least one. Returns true while there is something left to
  ///   create.
  /// </summary>
  /// <param name="time">How long to go on. What is being created when it passes still has to end.</param>
  /// <exception cref="AssetException">A shader is missing or is not valid. The setup can only be disposed after that.</exception>
  public bool Advance(TimeSpan time) {
    Verify();
    return _renderer.Plan.Advance(time);
  }

  /// <summary>Sets the image used by the overlay, which the renderer keeps, in place of the previous one.</summary>
  public void SetOverlayImage(ImageData image) {
    Verify();
    _renderer.SetOverlayImage(image);
  }

  /// <inheritdoc cref="SceneRenderer.RenderOverlay" />
  public bool RenderOverlay(RenderFrame frame) {
    Verify();
    return _renderer.RenderOverlay(frame);
  }

  /// <summary>Returns the renderer, which the game disposes from then on.</summary>
  /// <exception cref="InvalidOperationException">There is something left to create.</exception>
  public SceneRenderer Complete() {
    Verify();
    if (!_renderer.Plan.IsComplete) {
      throw new InvalidOperationException("Advance until there is nothing left to create.");
    }

    _isClosed = true;
    return _renderer;
  }

  private void Verify()
    => ObjectDisposedException.ThrowIf(_isClosed, this);
}
