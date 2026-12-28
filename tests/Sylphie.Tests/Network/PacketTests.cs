// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Network;

namespace Sylphie.Tests.Network;

public sealed class PacketTests {
  private readonly static MessageCatalog _catalog = new MessageCatalog().Register<Note>(7);

  [Fact]
  public void ReaderReturnsWhatWasWritten() {
    var writer = new PacketWriter();
    writer.WriteByte(200);
    writer.WriteUInt16(60_000);
    writer.WriteUInt32(4_000_000_000);
    writer.WriteInt32(-5);
    writer.WriteInt64(long.MinValue);
    writer.WriteString("Olá, você!");
    var reader = new PacketReader(writer.Written);
    Assert.Equal(200, reader.ReadByte());
    Assert.Equal(60_000, reader.ReadUInt16());
    Assert.Equal(4_000_000_000, reader.ReadUInt32());
    Assert.Equal(-5, reader.ReadInt32());
    Assert.Equal(long.MinValue, reader.ReadInt64());
    Assert.Equal("Olá, você!", reader.ReadString());
    reader.Complete();
  }

  [Fact]
  public void FrameStartsWithItsType()
    => Assert.Equal<byte>([7, 1, 0, 0, 0, 1, 0, (byte)'a'], _catalog.Encode(new Note(1, "a")));

  [Fact]
  public void CatalogReadsItsOwnFrames() {
    var note = new Note(42, "ação");
    Assert.Equal(note, _catalog.Decode(_catalog.Encode(note)));
  }

  [Theory]
  [InlineData(new byte[] { })]
  [InlineData(new byte[] { 9 })]
  [InlineData(new byte[] { 7, 1, 0 })]
  [InlineData(new byte[] { 7, 1, 0, 0, 0, 5, 0, 65 })]
  [InlineData(new byte[] { 7, 1, 0, 0, 0, 1, 0, 0xFF })]
  [InlineData(new byte[] { 7, 1, 0, 0, 0, 0, 0, 0 })]
  public void InvalidFramesAreRejected(byte[] frame)
    => Assert.Throws<ProtocolException>(() => _catalog.Decode(frame));

  [Fact]
  public void UnregisteredMessagesCannotBeSent()
    => Assert.Throws<ArgumentException>(() => new MessageCatalog().Encode(new Note(1, "")));

  [Fact]
  public void TheNumberZeroIsOfTheModule()
    => Assert.Throws<ArgumentOutOfRangeException>(() => new MessageCatalog().Register<Note>(0));
}
