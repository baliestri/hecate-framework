// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace Hecate.Tests.Assets;

/// <summary>A pack as a game could make it: an index, and each asset compressed on its own.</summary>
/// <remarks>It remembers which bytes were read.</remarks>
internal sealed class TestPack {
  private readonly byte[] _content;
  private readonly Dictionary<string, (int Start, int Length)> _index = new(StringComparer.Ordinal);

  private TestPack(byte[] content)
    => _content = content;

  /// <summary>The parts that were read, in order.</summary>
  public List<(int Start, int Length)> Reads { get; } = [];

  public int IndexLength { get; private set; }

  public static TestPack Create(params (string Name, byte[] Content)[] assets) {
    using var index = new MemoryStream();
    using var body = new MemoryStream();
    using var writer = new BinaryWriter(index, Encoding.UTF8);
    writer.Write(0);
    writer.Write(assets.Length);
    foreach (var (name, content) in assets) {
      var start = (int)body.Length;
      using (var compressor = new BrotliStream(body, CompressionLevel.Fastest, true)) { compressor.Write(content); }

      writer.Write(name);
      writer.Write(start);
      writer.Write((int)body.Length - start);
    }

    writer.Flush();
    byte[] pack = [.. index.ToArray(), .. body.ToArray()];
    BinaryPrimitives.WriteInt32LittleEndian(pack, (int)index.Length);
    return new TestPack(pack);
  }

  /// <summary>Where an asset is, compressed, from the start of the pack.</summary>
  public (int Start, int Length) Find(string name) {
    if (_index.Count == 0) { ReadIndex(); }

    return _index[name];
  }

  /// <summary>Opens the decompressed content of one asset.</summary>
  public Stream Open(string name) {
    var (start, length) = Find(name);
    Reads.Add((start, length));
    return new BrotliStream(new MemoryStream(_content, start, length, false), CompressionMode.Decompress);
  }

  private void ReadIndex() {
    IndexLength = BinaryPrimitives.ReadInt32LittleEndian(_content);
    Reads.Add((0, IndexLength));
    using var reader = new BinaryReader(new MemoryStream(_content, 4, IndexLength - 4, false), Encoding.UTF8);
    var count = reader.ReadInt32();
    for (var asset = 0; asset < count; asset++)
      _index.Add(reader.ReadString(), (IndexLength + reader.ReadInt32(), reader.ReadInt32()));
  }
}
