// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;

namespace Prototype.Scene.Tests;

public sealed class SceneFilesTests {
  [Theory]
  [InlineData(Landmark.Tower, "Tower")]
  [InlineData(Landmark.Arch, "Arch")]
  public async Task EachSceneHasItsLandmarkAndWhatTheyShare(Landmark landmark, string name) {
    var files = new SceneFiles(AppContext.BaseDirectory, landmark, TimeSpan.Zero);
    Assert.Equal(0, files.Progress);
    await files.LoadAsync(TestContext.Current.CancellationToken);
    Assert.Equal(1, files.Progress);
    Assert.Equal(["Block", "Marker", "Board", name, $"{name}_Ring"],
      files.Models.SelectMany(file => file.Nodes.Select(node => node.Name).Order(StringComparer.Ordinal)),
      StringComparer.Ordinal);
  }

  [Fact]
  public async Task AMissingFileSaysItsPath() {
    var files = new SceneFiles("nowhere", Landmark.Tower, TimeSpan.Zero);
    var error =
      await Assert.ThrowsAsync<AssetException>(() => files.LoadAsync(TestContext.Current.CancellationToken));
    Assert.Contains(Path.Combine("nowhere", "blocks.glb"), error.Message, StringComparison.Ordinal);
  }

  [Fact]
  public async Task TheDelayCanBeCancelled() {
    using var cancellation = new CancellationTokenSource();
    var loading = new SceneFiles(AppContext.BaseDirectory, Landmark.Tower, TimeSpan.FromHours(1))
      .LoadAsync(cancellation.Token);
    await Task.Delay(100, TestContext.Current.CancellationToken); // Enough for the wait to start.
    await cancellation.CancelAsync();
    await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
      loading.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));
  }
}
