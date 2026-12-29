// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;

namespace Sylphie.Tests.Assets;

public sealed class AssetSetTests : IDisposable {
  private readonly static TimeSpan _patience = TimeSpan.FromSeconds(10);
  private readonly CancellationTokenSource _cancellation = new();
  private readonly ManualScheduler _scheduler = new();

  private static CancellationToken Timeout => TestContext.Current.CancellationToken;

  public void Dispose()
    => _cancellation.Dispose();

  [Fact]
  public async Task LoadsWithoutAnyoneAsking() {
    var set = new AssetSet(Echo);
    var (first, second) = (set.Add("abc", GetLength), set.Add("de", (_, name) => name));
    var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    _ = set.LoadAsync(Timeout).ContinueWith(_ => done.SetResult(), Timeout, TaskContinuationOptions.None,
      TaskScheduler.Default);
    await Wait(done.Task);
    Assert.Equal((3, "de", 1f), (first.Value, second.Value, set.Progress));
  }

  [Fact]
  public async Task ReadsFromTheDiskByDefault() {
    var path = Path.GetTempFileName();
    try {
      await File.WriteAllBytesAsync(path, new byte[12], Timeout);
      var set = new AssetSet();
      var asset = set.Add(path, GetLength);
      await set.LoadAsync(Timeout);
      Assert.Equal((12, path), (asset.Value, asset.Path));
    }
    finally { File.Delete(path); }
  }

  [Fact]
  public async Task AMissingFileSaysItsPath() {
    var set = new AssetSet();
    set.Add("missing.glb", ModelLoader.Read);
    var error = await Assert.ThrowsAsync<AssetException>(() => set.LoadAsync(Timeout));
    Assert.Contains("missing.glb", error.Message, StringComparison.Ordinal);
    Assert.IsType<FileNotFoundException>(error.InnerException);
  }

  [Fact]
  public async Task ADamagedFileSaysItsPath() {
    var set = new AssetSet(Echo);
    set.Add("some/shape.glb", ModelLoader.Read);
    var error = await Assert.ThrowsAsync<AssetException>(() => set.LoadAsync(Timeout));
    Assert.StartsWith("Cannot load model 'some/shape.glb'", error.Message, StringComparison.Ordinal);
  }

  /// <summary>A download that takes too long also ends with a cancellation, which nobody asked for here.</summary>
  [Fact]
  public async Task ACancellationOfTheSourceIsAFailure() {
    var set = new AssetSet((_, _) => throw new TaskCanceledException("It took too long."));
    set.Add("far.glb", GetLength);
    var error = await Assert.ThrowsAsync<AssetException>(() => set.LoadAsync(Timeout));
    Assert.Contains("far.glb", error.Message, StringComparison.Ordinal);
  }

  [Fact]
  public void TheProgressCountsTheFilesThatAreReady() {
    var set = new AssetSet(Echo);
    foreach (var path in new[] { "a", "a long path", "b", "c" }) set.Add(path, GetLength);

    var loading = set.LoadAsync(_scheduler, _cancellation.Token);
    List<float> seen = [set.Progress];
    while (_scheduler.RunNext()) seen.Add(set.Progress);

    Assert.True(loading.IsCompletedSuccessfully);
    Assert.Equal([0, 0.25f, 0.5f, 0.75f, 1], seen.Distinct());
    Assert.Equal(seen.Order(), seen);
  }

  [Fact]
  public void AnEmptySetEndsComplete() {
    var set = new AssetSet(Echo);
    var loading = set.LoadAsync(_scheduler, _cancellation.Token);
    Assert.Equal(0, set.Progress);
    RunAll();
    Assert.True(loading.IsCompletedSuccessfully);
    Assert.Equal(1, set.Progress);
  }

  [Fact]
  public void AFailureStopsTheRestAndTheProgress() {
    List<string> decoded = [];
    var set = new AssetSet(Echo);
    var first = set.Add("a", Record);
    set.Add("b", Fail);
    set.Add("c", Record);
    var loading = set.LoadAsync(_scheduler, _cancellation.Token);
    RunAll();
    var error = Assert.IsType<AssetException>(loading.Exception?.InnerException);
    Assert.Contains("'b'", error.Message, StringComparison.Ordinal);
    Assert.IsType<FormatException>(error.InnerException);
    Assert.Equal(["a"], decoded);
    Assert.Equal(1f / 3, set.Progress);
    Assert.Throws<InvalidOperationException>(() => first.Value);

    string Record(byte[] content, string name) {
      decoded.Add(name);
      return name;
    }

    static int Fail(byte[] content, string name) {
      throw new FormatException("It is wrong.");
    }
  }

  /// <summary>The source answers at once, so nothing but the set itself lets other work run.</summary>
  [Fact]
  public void WithOneThreadOtherWorkRunsBetweenTheFiles() {
    var decoded = 0;
    var set = new AssetSet(Echo);
    for (var index = 0; index < 3; index++) set.Add("a", (_, _) => ++decoded);

    var loading = set.LoadAsync(_scheduler, _cancellation.Token);
    var before = 0;
    while (_scheduler.RunNext()) {
      Assert.InRange(decoded - before, 0, 1);
      before = decoded;
    }

    Assert.True(loading.IsCompletedSuccessfully);
    Assert.Equal(3, decoded);
  }

  [Fact]
  public async Task CancellingWaitsForTheReading() {
    var (hasStarted, end) = (NewSignal(), NewSignal());
    var set = new AssetSet(async (_, _) =>
    {
      hasStarted.SetResult();
      await end.Task.ConfigureAwait(false);
      return [1];
    });
    var decoded = 0;
    var asset = set.Add("a", (_, _) => ++decoded);
    var loading = set.LoadAsync(_cancellation.Token);
    await Wait(hasStarted.Task);
    await _cancellation.CancelAsync();
    await Task.Delay(50, Timeout);
    Assert.False(loading.IsCompleted);
    end.SetResult();
    await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Wait(loading));
    Assert.True(loading.IsCanceled);
    Assert.Equal((0, 0f), (decoded, set.Progress));
    Assert.Throws<InvalidOperationException>(() => asset.Value);
  }

  [Fact]
  public async Task TheSourceKnowsAboutTheCancellation() {
    var set = new AssetSet(async (_, cancellation) =>
    {
      await Task.Delay(System.Threading.Timeout.Infinite, cancellation).ConfigureAwait(false);
      return [];
    });
    set.Add("a", GetLength);
    var loading = set.LoadAsync(_cancellation.Token);
    await _cancellation.CancelAsync();
    await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Wait(loading));
    Assert.True(loading.IsCanceled);
  }

  [Fact]
  public async Task CancellingWaitsForTheDecoding() {
    var hasStarted = NewSignal();
    var end = new ManualResetEventSlim(); // Has nothing to release, because nobody asks for its handle.
    var set = new AssetSet(Echo);
    List<string> read = [];
    var asset = set.Add("a", (_, name) =>
    {
      read.Add(name);
      hasStarted.SetResult();
      end.Wait(_patience);
      return name;
    });
    set.Add("b", (_, name) =>
    {
      read.Add(name);
      return name;
    });
    var loading = set.LoadAsync(_cancellation.Token);
    await Wait(hasStarted.Task);
    await _cancellation.CancelAsync();
    Assert.False(loading.IsCompleted);
    end.Set();
    await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Wait(loading));
    Assert.Equal(["a"], read);
    Assert.Equal(0, set.Progress);
    Assert.Throws<InvalidOperationException>(() => asset.Value);
  }

  [Fact]
  public void CancellingBeforeStartingReadsNothing() {
    var reads = 0;
    var set = new AssetSet((_, _) =>
    {
      reads++;
      return new ValueTask<byte[]>([]);
    });
    set.Add("a", GetLength);
    _cancellation.Cancel();
    var loading = set.LoadAsync(_scheduler, _cancellation.Token);
    RunAll();
    Assert.True(loading.IsCanceled);
    Assert.Equal(0, reads);
  }

  /// <summary>Whoever delivers the content may be the thread of the window.</summary>
  [Fact]
  public async Task DoesNotDecodeInTheThreadThatDelivers() {
    var (hasStarted, content) = (NewSignal(), new TaskCompletionSource<byte[]>());
    var set = new AssetSet((_, _) =>
    {
      hasStarted.SetResult();
      return new ValueTask<byte[]>(content.Task);
    });
    var decoding = set.Add("a", (_, _) => Environment.CurrentManagedThreadId);
    var loading = set.LoadAsync(Timeout);
    await Wait(hasStarted.Task);
    await Task.Delay(50, Timeout);
    var delivering = 0;
    var thread = new Thread(() =>
    {
      delivering = Environment.CurrentManagedThreadId;
      content.SetResult([]);
      loading.Wait(_patience); // The thread stays busy, so its number is not used again.
    }) { IsBackground = true };
    thread.Start();
    await Wait(loading);
    Assert.NotEqual(delivering, decoding.Value);
  }

  [Fact]
  public void AValueWaitsForTheWholeSet() {
    var set = new AssetSet(Echo);
    var asset = set.Add("a", GetLength);
    set.Add("b", GetLength);
    var loading = set.LoadAsync(_scheduler, _cancellation.Token);
    while (set.Progress < 0.5f) Assert.True(_scheduler.RunNext());

    Assert.Throws<InvalidOperationException>(() => asset.Value);
    RunAll();
    Assert.True(loading.IsCompletedSuccessfully);
    Assert.Equal(1, asset.Value);
  }

  [Fact]
  public void LoadsOnlyOnce() {
    var set = new AssetSet(Echo);
    _ = set.LoadAsync(_scheduler, _cancellation.Token);
    Assert.Throws<InvalidOperationException>(() => { _ = set.LoadAsync(Timeout); });
    Assert.Throws<InvalidOperationException>(() => set.Add("late", GetLength));
    RunAll();
    Assert.Throws<InvalidOperationException>(() => { _ = set.LoadAsync(Timeout); });
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public void KeepsNothingAfterItEnds(bool isLoaded) {
    var set = new AssetSet(Echo);
    var (content, value) = Load(set, isLoaded);
    GC.Collect();
    GC.WaitForPendingFinalizers();
    GC.Collect();
    Assert.False(content.IsAlive);
    Assert.False(value.IsAlive);
    GC.KeepAlive(set);
  }

  private (WeakReference Content, WeakReference Value) Load(AssetSet set, bool isLoaded) {
    var (content, value) = (new WeakReference(null), new WeakReference(null));
    set.Add("a", (bytes, _) =>
    {
      content.Target = bytes;
      return value.Target = new object();
    });
    set.Add("b", (_, _) => isLoaded ? 1 : throw new FormatException("It is wrong."));
    var loading = set.LoadAsync(_scheduler, _cancellation.Token);
    RunAll();
    Assert.Equal(isLoaded, loading.IsCompletedSuccessfully);
    _ = loading.Exception;
    return (content, value);
  }

  private void RunAll() {
    while (_scheduler.RunNext()) { }
  }

  private static Task Wait(Task task)
    => task.WaitAsync(_patience, Timeout);

  private static TaskCompletionSource NewSignal()
    => new(TaskCreationOptions.RunContinuationsAsynchronously);

  /// <summary>Returns one byte for each letter of the path.</summary>
  private static ValueTask<byte[]> Echo(string path, CancellationToken cancellation)
    => new(new byte[path.Length]);

  private static int GetLength(byte[] content, string name)
    => content.Length;
}
