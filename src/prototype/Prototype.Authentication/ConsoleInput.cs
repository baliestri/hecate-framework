// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace Prototype.Authentication;

/// <summary>Reads the console in the background, so that who asks for a line never waits.</summary>
public sealed class ConsoleInput {
  private readonly ConcurrentQueue<string> _lines = new();

  /// <summary>Starts reading.</summary>
  public ConsoleInput()
    => new Thread(Read) { IsBackground = true, Name = "Console input" }.Start();

  /// <summary>Takes the next line, if there is one.</summary>
  public bool TryRead([NotNullWhen(true)] out string? line)
    => _lines.TryDequeue(out line);

  private void Read() {
    while (Console.ReadLine() is { } line) _lines.Enqueue(line);
  }
}
