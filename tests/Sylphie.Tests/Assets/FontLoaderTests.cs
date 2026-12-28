// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Buffers.Binary;
using System.Text;
using Sylphie.Assets;

namespace Sylphie.Tests.Assets;

/// <summary>The decoder trusts the file, so one that is damaged could end the whole program.</summary>
public sealed class FontLoaderTests {
  private const int RECORDS = 12;
  private const int RECORD_SIZE = 16;

  private readonly static byte[] _font =
    File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "VarelaRound-Regular.ttf"));

  /// <summary>The names of a font change nothing in what is drawn, so only a check of the file notices.</summary>
  [Fact]
  public void RefusesOneWrongByteInAnyTable() {
    byte[] content = [.. _font];
    content[FindTable("name")] ^= 1;
    VerifyRefused(content, "damaged");
    foreach (var table in new[] { "cmap", "glyf", "head", "loca", "maxp" }) {
      content = [.. _font];
      content[FindTable(table)] ^= 1;
      VerifyRefused(content, "damaged");
    }
  }

  [Fact]
  public void RefusesATableThatIsSomewhereElse() {
    byte[] content = [.. _font];
    BinaryPrimitives.WriteUInt32BigEndian(content.AsSpan(RECORDS + 8), uint.MaxValue);
    VerifyRefused(content, "damaged");
  }

  [Theory]
  [InlineData(12)]
  [InlineData(13)]
  [InlineData(1000)]
  [InlineData(50_000)]
  public void RefusesAnIncompleteFont(int length)
    => VerifyRefused(_font[..length], "damaged");

  [Fact]
  public void SaysThatSomethingElseIsNotAFont() {
    VerifyRefused([], "not a TrueType font");
    VerifyRefused(_font[..11], "not a TrueType font");
    VerifyRefused(new byte[100], "not a TrueType font");
  }

  /// <summary>Fonts of symbols are like this. The file is right, but the decoder cannot use it.</summary>
  [Fact]
  public void RefusesAFontWithoutUnicode() {
    byte[] content = [.. _font];
    var table = FindTable("cmap");
    var maps = BinaryPrimitives.ReadUInt16BigEndian(content.AsSpan(table + 2));
    var change = 0u;
    for (var map = 0; map < maps; map++) {
      var platform = content.AsSpan(table + 4 + map * 8, 4);
      change += 0x00010000 - BinaryPrimitives.ReadUInt32BigEndian(platform);
      BinaryPrimitives.WriteUInt32BigEndian(platform, 0x00010000); // Macintosh.
    }

    // Keeps the sum of the file right.
    var adjustment = content.AsSpan(FindTable("head") + 8);
    BinaryPrimitives.WriteUInt32BigEndian(adjustment, BinaryPrimitives.ReadUInt32BigEndian(adjustment) - change);
    VerifyRefused(content, "unicode");
  }

  private static int FindTable(string name) {
    for (var record = RECORDS;; record += RECORD_SIZE)
      if (_font.AsSpan(record, 4).SequenceEqual(Encoding.ASCII.GetBytes(name))) {
        return (int)BinaryPrimitives.ReadUInt32BigEndian(_font.AsSpan(record + 8));
      }
  }

  private static void VerifyRefused(byte[] content, string reason) {
    var error = Assert.Throws<AssetException>(() => FontLoader.Read(content, "some.ttf", 22));
    Assert.StartsWith("Cannot load font 'some.ttf': ", error.Message, StringComparison.Ordinal);
    Assert.Contains(reason, error.Message, StringComparison.Ordinal);
  }
}
