// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;

namespace Prototype.Scene;

/// <summary>The files of a scene, which are read while the window goes on. It needs no window.</summary>
public sealed class SceneFiles {
  private readonly Asset<ModelData>[] _models;
  private readonly AssetSet _set;

  /// <summary>Chooses the files of a scene.</summary>
  /// <param name="directory">Directory of the models.</param>
  /// <param name="landmark">Which scene.</param>
  /// <param name="delay">Time to wait before each file, as if it came from far away.</param>
  public SceneFiles(string directory, Landmark landmark, TimeSpan delay) {
    _set = delay == TimeSpan.Zero ? new AssetSet() : new AssetSet((path, stop) => ReadSlowlyAsync(path, delay, stop));
    // Meshes are drawn in this order. The blocks hide most of the board, so the GPU does less when they come first.
    string[] names = ["blocks", "board", landmark == Landmark.Arch ? "arch" : "tower"];
    _models = [.. names.Select(name => _set.Add(Path.Combine(directory, $"{name}.glb"), ModelLoader.Read))];
  }

  /// <summary>Part of the files that are ready, from 0 to 1.</summary>
  public float Progress => _set.Progress;

  /// <summary>Content of the files, after they are loaded.</summary>
  public IReadOnlyList<ModelData> Models => [.. _models.Select(model => model.Value)];

  /// <summary>Starts to read the files.</summary>
  public Task LoadAsync(CancellationToken cancellationToken)
    => _set.LoadAsync(cancellationToken);

  private static async ValueTask<byte[]> ReadSlowlyAsync(string path, TimeSpan delay, CancellationToken stop) {
    await Task.Delay(delay, stop).ConfigureAwait(false);
    return await File.ReadAllBytesAsync(path, stop).ConfigureAwait(false);
  }
}
