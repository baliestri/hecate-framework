// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Buffers.Binary;

namespace Sylphie.Assets;

/// <summary>Reads music from OGG files.</summary>
public static class MusicLoader {
  private const int PAGE_HEADER = 27;
  private const int CHECKSUM = 22;
  private const int LAST_PAGE = 4;

  private readonly static uint[] _checksums = MakeChecksums();

  /// <summary>Loads music in Vorbis, in mono or stereo, without decoding it.</summary>
  /// <exception cref="AssetException">
  ///   The file cannot be read, is damaged, has another format, or does not have
  ///   <see cref="SoundData.SAMPLE_RATE" /> samples per second.
  /// </exception>
  public static MusicData Load(string path) {
    ArgumentException.ThrowIfNullOrWhiteSpace(path);
    try { return Read(path); }
    catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException) {
      throw new AssetException($"Cannot load music '{path}': {error.Message}", error);
    }
  }

  private static MusicData Read(string path) {
    var content = File.ReadAllBytes(path);
    CheckPages(content);

    // The decoder needs an array that never moves.
    var file = GC.AllocateUninitializedArray<byte>(content.Length, true);
    content.CopyTo(file, 0);
    var music = new MusicData(file);
    using var reader = music.Open();
    SoundFormat.Check(reader.SampleRate, reader.Channels);
    if (reader.Read(stackalloc float[2]) == 0) { throw new InvalidDataException("It has no samples."); }

    return music;
  }

  /// <summary>
  ///   Checks that every page is as it was written. The decoder trusts the file: a wrong byte can make it ask for a lot
  ///   of memory, or return samples that are not numbers.
  /// </summary>
  private static void CheckPages(ReadOnlySpan<byte> file) {
    if (!file.StartsWith("OggS"u8)) { throw new InvalidDataException("It is not an OGG file."); }

    var isLast = false;
    while (!file.IsEmpty) {
      if (file.Length < PAGE_HEADER ||
          file.Length < PAGE_HEADER + file[PAGE_HEADER - 1]) {
        throw new InvalidDataException("It ends before its content.");
      }

      var size = PAGE_HEADER + file[PAGE_HEADER - 1];
      foreach (var part in file[PAGE_HEADER..size]) size += part;

      if (file.Length < size) { throw new InvalidDataException("It ends before its content."); }

      if (GetChecksum(file[..size]) != BinaryPrimitives.ReadUInt32LittleEndian(file[CHECKSUM..])) {
        throw new InvalidDataException("It is damaged.");
      }

      isLast = (file[5] & LAST_PAGE) != 0;
      file = file[size..];
    }

    if (!isLast) { throw new InvalidDataException("It ends before its content."); }
  }

  /// <summary>Returns the checksum of a page, which counts its own place as zeros.</summary>
  private static uint GetChecksum(ReadOnlySpan<byte> page) {
    var checksum = Add(0, page[..CHECKSUM]);
    checksum = Add(checksum, stackalloc byte[4]);
    return Add(checksum, page[(CHECKSUM + 4)..]);
  }

  private static uint Add(uint checksum, ReadOnlySpan<byte> bytes) {
    foreach (var value in bytes) checksum = checksum << 8 ^ _checksums[checksum >> 24 ^ value];

    return checksum;
  }

  private static uint[] MakeChecksums() {
    const uint POLYNOMIAL = 0x04C11DB7;
    var checksums = new uint[256];
    for (var index = 0u; index < checksums.Length; index++) {
      var checksum = index << 24;
      for (var bit = 0; bit < 8; bit++) checksum = checksum << 1 ^ (checksum >> 31) * POLYNOMIAL;

      checksums[index] = checksum;
    }

    return checksums;
  }
}
