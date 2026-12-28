// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Scene.Tests;

public sealed class ReloadStatisticsTests {
  [Theory]
  [InlineData(1, 1)]
  [InlineData(3, 3)]
  [InlineData(200, 11)]
  public void ShowsSomeOfTheScenesUntilTheLast(int total, int lines) {
    var statistics = new ReloadStatistics(total);
    using var output = new StringWriter();
    for (var count = 1; count < total; count++) Assert.True(statistics.Count(output));

    Assert.False(statistics.Count(output));
    var written = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
    Assert.Equal(lines, written.Length);
    Assert.StartsWith("scenes=1 ", written[0], StringComparison.Ordinal);
    Assert.StartsWith($"scenes={total} ", written[^1], StringComparison.Ordinal);
  }
}
