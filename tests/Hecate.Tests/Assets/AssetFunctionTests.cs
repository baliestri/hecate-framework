// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;
using Hecate.Assets;

namespace Hecate.Tests.Assets;

/// <summary>Assets that a function of the game loads, from the name to the value.</summary>
public sealed class AssetFunctionTests : IDisposable {
  private readonly static TimeSpan _patience = TimeSpan.FromSeconds(10);
  private readonly CancellationTokenSource _cancellation = new();
  private readonly List<string> _released = [];
  private readonly ManualScheduler _scheduler = new();

  private static CancellationToken Timeout => TestContext.Current.CancellationToken;

  public void Dispose()
    => _cancellation.Dispose();

  [Fact]
  public async Task LoadsAFileAPackAndSomethingMadeInCodeTogether() {
    var path = Path.GetTempFileName();
    try {
      await File.WriteAllBytesAsync(path, new byte[12], Timeout);
      var pack = TestPack.Create(("words", "some words"u8.ToArray()));
      var set = new AssetSet();
      var file = set.Add(path, (content, _) => content.Length);
      var words = set.AddAsync("words", async (name, stop) =>
      {
        using var reader = new StreamReader(pack.Open(name));
        return await reader.ReadToEndAsync(stop).ConfigureAwait(false);
      });
      var made = set.AddAsync("made", (name, _) => ValueTask.FromResult(name.Length));
      await Wait(set.LoadAsync(Timeout));
      Assert.Equal((12, "some words", 4, 1f), (file.Value, words.Value, made.Value, set.Progress));
      Assert.Equal(("words", "made"), (words.Path, made.Path));
    }
    finally { File.Delete(path); }
  }

  [Fact]
  public async Task ReadsOnlyTheIndexAndOneAssetOfAPack() {
    var pack = TestPack.Create(("a", new byte[500]), ("b", [1, 2, 3]), ("c", new byte[900]));
    var set = new AssetSet();
    var asset = set.AddAsync("b", async (name, stop) =>
    {
      var content = new byte[3];
      var source = pack.Open(name);
      await using (source.ConfigureAwait(false)) { await source.ReadExactlyAsync(content, stop).ConfigureAwait(false); }

      return content;
    });
    await Wait(set.LoadAsync(Timeout));
    Assert.Equal<byte>([1, 2, 3], asset.Value);
    Assert.Equal([(0, pack.IndexLength), pack.Find("b")], pack.Reads);
  }

  /// <summary>Everything runs in this thread, so the memory that it allocates is all of it.</summary>
  [Fact]
  public void APreparedMeshGoesStraightToItsArrays() {
    _ = Measure(64); // The first time also allocates what stays in the program.
    var (small, large) = (Measure(1_000), Measure(100_000));
    Assert.InRange(large - small, -1_024, 1_024);

    // What is allocated besides the arrays of the mesh.
    long Measure(int count) {
      var content = new byte[count * (Marshal.SizeOf<MeshVertex>() + sizeof(uint))];
      content.AsSpan().Fill(1);
      var source = new MemoryStream(content); // Has nothing to release.
      var set = new AssetSet();
      var mesh = set.AddAsync("mesh", (_, _) =>
      {
        var (vertices, indices) = (new MeshVertex[count], new uint[count]);
        source.ReadExactly(MemoryMarshal.AsBytes(vertices.AsSpan()));
        source.ReadExactly(MemoryMarshal.AsBytes(indices.AsSpan()));
        return ValueTask.FromResult((Vertices: vertices, Indices: indices));
      });
      var before = GC.GetAllocatedBytesForCurrentThread();
      var loading = set.LoadAsync(_scheduler, _cancellation.Token);
      RunAll();
      var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
      Assert.True(loading.IsCompletedSuccessfully);
      Assert.NotEqual(Vector3.Zero, mesh.Value.Vertices[^1].Position);
      Assert.Equal(0x01010101u, mesh.Value.Indices[^1]);
      return allocated - content.Length;
    }
  }

  [Fact]
  public async Task CancellingReachesTheFunctionAndWaitsForIt() {
    var (hasStarted, isCancelled, end) = (NewSignal(), NewSignal(), NewSignal());
    var set = new AssetSet();
    var asset = set.AddAsync("a", async (_, stop) =>
    {
      await using var registration = stop.Register(isCancelled.SetResult).ConfigureAwait(false);
      hasStarted.SetResult();
      await end.Task.ConfigureAwait(false);
      stop.ThrowIfCancellationRequested();
      return 1;
    });
    var loading = set.LoadAsync(_cancellation.Token);
    await Wait(hasStarted.Task);
    await _cancellation.CancelAsync();
    await Wait(isCancelled.Task);
    await Task.Delay(50, Timeout);
    Assert.False(loading.IsCompleted);
    end.SetResult();
    await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Wait(loading));
    Assert.True(loading.IsCanceled);
    Assert.Throws<InvalidOperationException>(() => asset.Value);
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public void AnErrorOfTheFunctionHasTheName(bool isLate) {
    var set = new AssetSet();
    set.AddAsync<int>("tower", async (_, _) =>
    {
      if (isLate) { await Task.Yield(); }

      throw new FormatException("It is wrong.");
    });
    var error = Assert.IsType<AssetException>(GetError(Load(set)));
    Assert.Equal("Cannot load 'tower': It is wrong.", error.Message);
    Assert.IsType<FormatException>(error.InnerException);
  }

  [Fact]
  public void AnErrorThatAlreadyHasTheNameStaysAsItIs() {
    var original = new AssetException("The tower fell.");
    var set = new AssetSet();
    set.AddAsync<int>("tower", (_, _) => throw original);
    Assert.Same(original, GetError(Load(set)));
  }

  [Fact]
  public void ACancellationThatNobodyAskedForIsAFailure() {
    var set = new AssetSet();
    set.AddAsync<int>("far", (_, _) => throw new TaskCanceledException("It took too long."));
    Assert.IsType<AssetException>(GetError(Load(set)));
  }

  [Fact]
  public void AFailureReleasesWhatWasReadyOnce() {
    var set = new AssetSet();
    var first = set.AddAsync("a", Create, Release);
    set.AddAsync<string>("b", (_, _) => throw new FormatException("It is wrong."), Release);
    set.AddAsync("c", Create, Release);
    Assert.IsType<FormatException>(GetError(Load(set))?.InnerException);
    Assert.Equal(["a"], _released);
    Assert.Empty(set.ReleaseErrors);
    Assert.Throws<InvalidOperationException>(() => first.Value);
  }

  [Fact]
  public void ASuccessReleasesNothing() {
    var set = new AssetSet();
    var asset = set.AddAsync("a", Create, Release);
    Assert.True(Load(set).IsCompletedSuccessfully);
    _cancellation.Cancel(); // Too late to change anything.
    RunAll();
    Assert.Equal("a", asset.Value);
    Assert.Empty(_released);
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public void AValueThatArrivesAfterTheCancellationIsReleased(bool isLast) {
    var set = new AssetSet();
    set.AddAsync("a", (name, _) =>
    {
      _cancellation.Cancel();
      return Create(name, CancellationToken.None);
    }, Release);
    if (!isLast) { set.AddAsync("b", Create, Release); }

    Assert.True(Load(set).IsCanceled);
    Assert.Equal(["a"], _released);
  }

  [Fact]
  public void AValueWithoutAReleaseIsNeverDisposedOf() {
    var borrowed = new MemoryStream(); // Has nothing to release.
    var set = new AssetSet();
    set.AddAsync("a", (_, _) => ValueTask.FromResult(borrowed));
    set.AddAsync("b", Create, Release);
    set.AddAsync<int>("c", (_, _) => throw new FormatException("It is wrong."));
    Assert.NotNull(GetError(Load(set)));
    Assert.Equal(["b"], _released);
    Assert.True(borrowed.CanRead);
  }

  [Fact]
  public async Task ReleasesFromTheLastToTheFirstAndWaits() {
    var (hasStarted, end) = (NewSignal(), NewSignal());
    var set = new AssetSet();
    set.AddAsync("a", Create, Release);
    set.AddAsync("b", Create, async name =>
    {
      hasStarted.SetResult();
      await end.Task.ConfigureAwait(false);
      Release(name);
    });
    set.AddAsync("c", Create, Release);
    set.AddAsync<int>("d", (_, _) => throw new FormatException("It is wrong."));
    var loading = set.LoadAsync(Timeout);
    await Wait(hasStarted.Task);
    await Task.Delay(50, Timeout);
    Assert.False(loading.IsCompleted);
    Assert.Equal(["c"], _released);
    end.SetResult();
    await Assert.ThrowsAsync<AssetException>(() => Wait(loading));
    Assert.Equal(["c", "b", "a"], _released);
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public void AReleaseThatFailsStopsNothingAndIsSeen(bool isCancelled) {
    var set = new AssetSet();
    set.AddAsync("a", Create, Release);
    set.AddAsync("b", Create, _ => throw new IOException("It is stuck."));
    set.AddAsync("c", Create, async _ =>
    {
      await Task.Yield();
      throw new IOException("It is stuck too.");
    });
    set.AddAsync("d", Create, Release);
    set.AddAsync("e", (_, _) =>
    {
      if (!isCancelled) { throw new FormatException("It is wrong."); }

      _cancellation.Cancel();
      return new ValueTask<int>(1);
    });
    var loading = set.LoadAsync(_scheduler, _cancellation.Token);
    while (!loading.IsCompleted) {
      Assert.Empty(set.ReleaseErrors);
      Assert.True(_scheduler.RunNext());
    }

    Assert.Equal(isCancelled, loading.IsCanceled);
    if (!isCancelled) { Assert.IsType<FormatException>(GetError(loading)?.InnerException); }

    Assert.Equal(["d", "a"], _released);
    Assert.Equal(["Cannot release 'c': It is stuck too.", "Cannot release 'b': It is stuck."],
      set.ReleaseErrors.Select(error => error.Message), StringComparer.Ordinal);
    Assert.All(set.ReleaseErrors, error => Assert.IsType<IOException>(error.InnerException));
  }

  /// <summary>Whoever completes the work of a function may be the thread of the window.</summary>
  [Fact]
  public async Task NothingStartsInTheThreadThatDelivers() {
    var (hasStarted, first) = (NewSignal(), new TaskCompletionSource<int>());
    var (hasReleased, release) = (NewSignal(), new TaskCompletionSource());
    List<int> threads = [];
    var set = new AssetSet();
    set.AddAsync("a", (_, _) =>
    {
      hasStarted.SetResult();
      return new ValueTask<int>(first.Task);
    }, _ => threads.Add(Environment.CurrentManagedThreadId));
    set.AddAsync("b", (_, _) =>
    {
      threads.Add(Environment.CurrentManagedThreadId);
      return ValueTask.FromResult(1);
    }, _ =>
    {
      threads.Add(Environment.CurrentManagedThreadId);
      hasReleased.SetResult();
      return new ValueTask(release.Task);
    });
    var failure = new TaskCompletionSource<int>();
    var hasReachedTheLast = NewSignal();
    set.AddAsync("c", (_, _) =>
    {
      hasReachedTheLast.SetResult();
      return new ValueTask<int>(failure.Task);
    });
    var loading = set.LoadAsync(Timeout);
    await Wait(hasStarted.Task);
    await Task.Delay(50, Timeout);
    var delivering = 0;
    var thread = new Thread(() =>
    {
      delivering = Environment.CurrentManagedThreadId;
      first.SetResult(1);
      hasReachedTheLast.Task.Wait(_patience);
      Thread.Sleep(50); // Lets the set wait for each one, so that what comes next could run here.
      failure.SetException(new FormatException("It is wrong."));
      hasReleased.Task.Wait(_patience);
      Thread.Sleep(50);
      release.SetResult();
      ((IAsyncResult)loading).AsyncWaitHandle.WaitOne(_patience); // Stays busy, so its number is not used again.
    }) { IsBackground = true };
    thread.Start();
    await Assert.ThrowsAsync<AssetException>(() => Wait(loading));
    Assert.Equal(3, threads.Count);
    Assert.DoesNotContain(delivering, threads);
  }

  [Fact]
  public void WithOneThreadOtherWorkRunsBetweenTheAssetsAndWhereTheFunctionLetsIt() {
    List<string> steps = [];
    var set = new AssetSet();
    set.AddAsync("a", (_, _) => Record("a"));
    set.AddAsync("b", (_, _) => Record("b"));
    set.AddAsync("c", async (_, _) =>
    {
      await Record("c1").ConfigureAwait(true);
      await Task.Yield();
      return await Record("c2").ConfigureAwait(true);
    });
    var loading = set.LoadAsync(_scheduler, _cancellation.Token);
    var before = 0;
    while (_scheduler.RunNext()) {
      Assert.InRange(steps.Count - before, 0, 1);
      before = steps.Count;
    }

    Assert.True(loading.IsCompletedSuccessfully);
    Assert.Equal(["a", "b", "c1", "c2"], steps);

    ValueTask<int> Record(string step) {
      steps.Add(step);
      return ValueTask.FromResult(1);
    }
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public void KeepsNothingAfterItEnds(bool isLoaded) {
    var set = new AssetSet();
    var value = LoadAndForget(set, isLoaded);
    GC.Collect();
    GC.WaitForPendingFinalizers();
    GC.Collect();
    Assert.False(value.IsAlive);
    GC.KeepAlive(set);
  }

  [Fact]
  public void RefusesWhatCannotBeLoaded() {
    var set = new AssetSet();
    Assert.Throws<ArgumentException>(() => set.AddAsync(" ", Create));
    Assert.Throws<ArgumentNullException>(() => set.AddAsync<int>("a", null!));
    Assert.Throws<ArgumentNullException>(() => set.AddAsync("a", Create, (Action<string>)null!));
    Assert.Throws<ArgumentNullException>(() => set.AddAsync("a", Create, null!));
    _ = Load(set);
    Assert.Throws<InvalidOperationException>(() => set.AddAsync("late", Create));
  }

  private WeakReference LoadAndForget(AssetSet set, bool isLoaded) {
    var value = new WeakReference(null);
    set.AddAsync("a", (_, _) => ValueTask.FromResult(value.Target = new object()), _ => { });
    set.AddAsync("b", (_, _) => isLoaded ? new ValueTask<int>(1) : throw new FormatException("It is wrong."));
    var loading = Load(set);
    Assert.Equal(isLoaded, loading.IsCompletedSuccessfully);
    Assert.NotNull(value.Target);
    _ = loading.Exception;
    return value;
  }

  private Task Load(AssetSet set) {
    var loading = set.LoadAsync(_scheduler, _cancellation.Token);
    RunAll();
    Assert.True(loading.IsCompleted);
    return loading;
  }

  private void RunAll() {
    while (_scheduler.RunNext()) { }
  }

  private static ValueTask<string> Create(string name, CancellationToken cancellation)
    => new(name);

  private void Release(string name)
    => _released.Add(name);

  private static Exception? GetError(Task loading)
    => loading.Exception?.InnerException;

  private static Task Wait(Task task)
    => task.WaitAsync(_patience, Timeout);

  private static TaskCompletionSource NewSignal()
    => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
