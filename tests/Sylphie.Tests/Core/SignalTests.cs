// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Core;

namespace Sylphie.Tests.Core;

public sealed class SignalTests {
  private readonly SignalWatcher _watcher;
  private int _changes;

  public SignalTests()
    => _watcher = new SignalWatcher(() => _changes++);

  [Fact]
  public void OnlyAnotherValueIsAChange() {
    var health = new Signal<int>(100);
    Assert.Equal(100, _watcher.Watch(() => health.Value));
    health.Value = 100;
    Assert.Equal(0, _changes);
    health.Value = 90;
    Assert.Equal(1, _changes);
  }

  [Fact]
  public void ChangesBeforeTheNextReadingCountOnce() {
    var health = new Signal<int>(100);
    _watcher.Watch(() => health.Value);
    health.Value = 90;
    health.Value = 80;
    Assert.Equal(1, _changes);
    Assert.Equal(80, _watcher.Watch(() => health.Value));
    health.Value = 70;
    Assert.Equal(2, _changes);
  }

  [Fact]
  public void OnlyWhatTheLastReadingUsedMatters() {
    var isShort = new Signal<bool>(true);
    var nick = new Signal<string>("Ana");
    var name = new Signal<string>("Ana Maria");
    _watcher.Watch(() => isShort.Value ? nick.Value : name.Value);
    name.Value = "Ana Clara";
    Assert.Equal(0, _changes);
    isShort.Value = false;
    Assert.Equal("Ana Clara", _watcher.Watch(() => isShort.Value ? nick.Value : name.Value));
    Assert.Equal(0, nick.WatcherCount);
    name.Value = "Ana";
    Assert.Equal(2, _changes);
  }

  [Fact]
  public void AListTellsAboutItsItems() {
    var items = new SignalList<string>();
    var changes = 0;
    foreach (var change in new Action[] {
               () => items.Add("b"), () => items.Insert(0, "a"), () => items[1] = "c", () => items.Remove("a"),
               () => items.RemoveAt(0)
             }) {
      _watcher.Watch(() => items.Count);
      change();
      Assert.Equal(++changes, _changes);
    }

    _watcher.Watch(() => string.Concat(items));
    items.Clear();
    Assert.False(items.Remove("a"));
    Assert.Equal(changes, _changes);
  }

  [Fact]
  public void ReadingCannotWrite() {
    var health = new Signal<int>(100);
    Assert.Throws<InvalidOperationException>(() => _watcher.Watch(() => health.Value = 1));
    // The failure leaves nothing behind.
    health.Value = 90;
    Assert.Equal(90, health.Value);
  }

  [Fact]
  public void AWatcherWithoutSignalsSaysSo() {
    _watcher.Watch(() => 1);
    Assert.False(_watcher.HasSources);
  }

  [Fact]
  public void ADisposedWatcherIsForgotten() {
    var health = new Signal<int>(100);
    _watcher.Watch(() => health.Value);
    _watcher.Dispose();
    health.Value = 90;
    Assert.Equal(0, _changes);
    Assert.Equal(0, health.WatcherCount);
  }

  [Fact]
  public async Task AnotherThreadCannotChangeWhatIsWatched() {
    var health = new Signal<int>(100);
    _watcher.Watch(() => health.Value);
    var thread = Environment.CurrentManagedThreadId;
    await Task.Factory.StartNew(() =>
    {
      Assert.NotEqual(thread, Environment.CurrentManagedThreadId);
      Assert.Throws<InvalidOperationException>(() => health.Value = 90);
    }, TestContext.Current.CancellationToken, TaskCreationOptions.LongRunning, TaskScheduler.Default);
  }
}
