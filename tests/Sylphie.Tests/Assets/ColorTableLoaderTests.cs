// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Text;
using Sylphie.Assets;

namespace Sylphie.Tests.Assets;

public sealed class ColorTableLoaderTests : IDisposable {
  private const string COLORS = "0 0 0\n1 0 0\n0 1 0\n1 1 0\n0 0 1\n1 0 1\n0 1 1\n1 1 1\n";
  private readonly string _path = Path.GetTempFileName();

  public void Dispose()
    => File.Delete(_path);

  /// <summary>The order of the file is kept, with red first.</summary>
  [Fact]
  public void ReadsTheColorsInTheirOrder() {
    File.WriteAllText(_path, $"LUT_3D_SIZE 2\n{COLORS}");
    var table = ColorTableLoader.Load(_path);
    Assert.Equal(2, table.Size);
    Assert.Equal([0, 0, 0, 1, 0, 0, 0, 1, 0, 1, 1, 0, 0, 0, 1, 1, 0, 1, 0, 1, 1, 1, 1, 1], table.Values);
  }

  /// <summary>What the editors write around the colors.</summary>
  [Theory]
  [InlineData("# A comment\n\nTITLE \"Dusk # 2\"\nLUT_3D_SIZE 2\nDOMAIN_MIN 0 0 0\nDOMAIN_MAX 1.0 1.0 1.0\n\n")]
  [InlineData("DOMAIN_MAX 1 1 1\nTITLE\n  LUT_3D_SIZE\t2  \n#0 0 0\n")]
  [InlineData("LUT_3D_SIZE 2\nLUT_3D_INPUT_RANGE 0.0 1.0\n")]
  [InlineData("\uFEFFLUT_3D_SIZE 2\n")]
  public void AcceptsWhatComesBeforeTheColors(string header)
    => Assert.Equal(24, Read(header + COLORS + "\n# The end\n\n").Values.Length);

  [Theory]
  [InlineData("\r\n")]
  [InlineData("\n")]
  [InlineData("\r")]
  public void AcceptsTheLinesOfAnySystem(string end)
    => Assert.Equal(1, Read($"LUT_3D_SIZE 2\n{COLORS}".Replace("\n", end, StringComparison.Ordinal)).Values[^1]);

  [Fact]
  public void AcceptsAFileWithoutTheLastEndOfLine()
    => Assert.Equal(1, Read($"LUT_3D_SIZE 2\n{COLORS.TrimEnd()}").Values[^1]);

  [Fact]
  public void ReadsEveryWayToWriteANumber()
    => Assert.Equal([-0.25f, 1.5f, 0.00012f],
      Read($"LUT_3D_SIZE 2\n-0.25\t+1.5  1.2e-4\n{COLORS[6..]}").Values[..3]);

  /// <summary>A comma for the decimals of the system does not change what a file means.</summary>
  [Fact]
  public void DoesNotDependOnTheLanguageOfTheSystem() {
    var before = CultureInfo.CurrentCulture;
    try {
      CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("pt-BR");
      Assert.Equal(0.5f, Read($"LUT_3D_SIZE 2\n0.5 0 0\n{COLORS[6..]}").Values[0]);
    }
    finally { CultureInfo.CurrentCulture = before; }
  }

  [Theory]
  [InlineData(2)]
  [InlineData(65)]
  public void AcceptsItsLimits(int size) {
    var table = Read($"LUT_3D_SIZE {size}\n" + Repeat("0.5 0.5 0.5\n", size * size * size));
    Assert.Equal(size, table.Size);
    Assert.Equal(size * size * size * 3, table.Values.Length);
  }

  [Theory]
  [InlineData("", "LUT_3D_SIZE")]
  [InlineData("TITLE \"Empty\"\n", "LUT_3D_SIZE")]
  [InlineData("0 0 0\nLUT_3D_SIZE 2\n", "Line 1", "LUT_3D_SIZE")]
  [InlineData("LUT_3D_SIZE 1\n", "Line 1", "from 2 to 65")]
  [InlineData("\n\nLUT_3D_SIZE 66\n", "Line 3", "from 2 to 65")]
  [InlineData("LUT_3D_SIZE two\n", "Line 1", "from 2 to 65")]
  [InlineData("LUT_3D_SIZE\n", "Line 1", "from 2 to 65")]
  [InlineData("LUT_3D_SIZE 2 2\n", "Line 1", "from 2 to 65")]
  [InlineData("LUT_3D_SIZE 2\nLUT_3D_SIZE 2\n", "Line 2", "second")]
  [InlineData("LUT_1D_SIZE 16\n", "Line 1", "one dimension")]
  [InlineData("LUT_3D_SIZE 2\nDOMAIN_MIN 0 0 -1\n", "Line 2", "0 to 1")]
  [InlineData("LUT_3D_SIZE 2\nDOMAIN_MAX 1 4 1\n", "Line 2", "0 to 1")]
  [InlineData("LUT_3D_SIZE 2\nDOMAIN_MAX 1\n", "Line 2", "0 to 1")]
  [InlineData("LUT_3D_SIZE 2\nLUT_3D_INPUT_RANGE 0 2\n", "Line 2", "0 to 1")]
  [InlineData("LUT_3D_SIZE 2\nGAMMA 2.2\n", "Line 2", "GAMMA")]
  [InlineData("LUT_3D_SIZE 2\n0 0\n", "Line 2", "three numbers")]
  [InlineData("LUT_3D_SIZE 2\n0 0 0 1\n", "Line 2", "three numbers")]
  [InlineData("LUT_3D_SIZE 2\n0 0 zero\n", "Line 2", "three numbers")]
  [InlineData("LUT_3D_SIZE 2\n0,5 0 0\n", "Line 2", "three numbers")]
  [InlineData("LUT_3D_SIZE 2\n0 NaN 0\n", "Line 2", "three numbers")]
  [InlineData("LUT_3D_SIZE 2\n0 0 Infinity\n", "Line 2", "three numbers")]
  [InlineData("LUT_3D_SIZE 2\n0 0 1e99\n", "Line 2", "three numbers")]
  [InlineData("LUT_3D_SIZE 2\n0 0 0\nTITLE \"Late\"\n", "Line 3", "TITLE")]
  [InlineData("LUT_3D_SIZE 2\n0 0 0\n", "has 1 color", "needs 8")]
  [InlineData("LUT_3D_SIZE 2\n" + COLORS + "1 1 1\n", "Line 10", "8 colors")]
  [InlineData("\u0089PNG\r\n", "Line 1")]
  public void SaysWhatIsWrong(string file, params string[] expected) {
    var error = Assert.Throws<AssetException>(() => Read(file));
    Assert.StartsWith("Cannot load color table 'look.cube': ", error.Message, StringComparison.Ordinal);
    foreach (var part in expected) Assert.Contains(part, error.Message, StringComparison.Ordinal);
  }

  /// <summary>Something else with the name of a table, which can have one line of any length.</summary>
  [Fact]
  public void AMessageShowsLittleOfTheFile()
    => Assert.True(Assert.Throws<AssetException>(() => Read(new string('X', 100000))).Message.Length < 200);

  [Fact]
  public void AMissingFileSaysItsName() {
    var error = Assert.Throws<AssetException>(() => ColorTableLoader.Load("missing.cube"));
    Assert.StartsWith("Cannot load color table 'missing.cube': ", error.Message, StringComparison.Ordinal);
  }

  private static ColorTableData Read(string file)
    => ColorTableLoader.Read(Encoding.UTF8.GetBytes(file), "look.cube");

  private static string Repeat(string text, int count)
    => new StringBuilder().Insert(0, text, count).ToString();
}
