// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Tests.Assets;

/// <summary>Runs one piece of work each time that the test asks, like a program with a single thread.</summary>
internal sealed class ManualScheduler : TaskScheduler {
  private readonly Queue<Task> _tasks = [];

  public override int MaximumConcurrencyLevel => 1;

  /// <summary>Runs the next piece in this thread. Returns false when there is none.</summary>
  public bool RunNext()
    => _tasks.TryDequeue(out var task) && TryExecuteTask(task);

  protected override IEnumerable<Task> GetScheduledTasks()
    => _tasks;

  protected override void QueueTask(Task task)
    => _tasks.Enqueue(task);

  protected override bool TryExecuteTaskInline(Task task, bool taskWasPreviouslyQueued)
    => false;
}
