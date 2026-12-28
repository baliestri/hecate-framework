// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Buffers.Binary;

namespace Sylphie.Assets;

/// <summary>Reads sounds from WAV files.</summary>
public static class SoundLoader {
  private const int HEADER = 12;
  private const int CHUNK_HEADER = 8;
  private const int PCM = 1;
  private const int FLOAT = 3;
  private const int EXTENSIBLE = 0xFFFE;

  /// <summary>Loads a sound of 16 or 24 bits, or of 32 bits in floating point, in mono or stereo.</summary>
  /// <exception cref="AssetException">
  ///   The file cannot be read, has another format, or does not have <see cref="SoundData.SAMPLE_RATE" /> samples per
  ///   second.
  /// </exception>
  public static SoundData Load(string path)
    => Read(AssetFile.Read(path, "sound"), path);

  /// <summary>Reads a sound that is already in memory, with the same limits as <see cref="Load" />.</summary>
  /// <param name="content">Whole content of the file, which does not change.</param>
  /// <param name="name">Name of the file, for the message of an error.</param>
  /// <exception cref="AssetException">The content is not a sound, or is not one that can be used.</exception>
  public static SoundData Read(byte[] content, string name) {
    ArgumentNullException.ThrowIfNull(content);
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    try { return Decode(content); }
    catch (InvalidDataException error) {
      throw new AssetException($"Cannot load sound '{name}': {error.Message}", error);
    }
  }

  private static SoundData Decode(ReadOnlySpan<byte> file) {
    if (file.Length < HEADER ||
        !file[..4].SequenceEqual("RIFF"u8) ||
        !file[8..HEADER].SequenceEqual("WAVE"u8)) {
      throw new InvalidDataException("It is not a WAV file.");
    }

    var format = FindChunk(file, "fmt "u8);
    var data = FindChunk(file, "data"u8);
    if (format.Length < 16) { throw new InvalidDataException("Its format is not complete."); }

    int encoding = BinaryPrimitives.ReadUInt16LittleEndian(format);
    int channels = BinaryPrimitives.ReadUInt16LittleEndian(format[2..]);
    var rate = BinaryPrimitives.ReadUInt32LittleEndian(format[4..]);
    int bits = BinaryPrimitives.ReadUInt16LittleEndian(format[14..]);
    // The real encoding of this format is at the beginning of the identifier that ends it.
    if (encoding == EXTENSIBLE &&
        format.Length >= 40) { encoding = BinaryPrimitives.ReadUInt16LittleEndian(format[24..]); }

    SoundFormat.Check(rate, channels);
    if ((encoding, bits) is not ((PCM, 16) or (PCM, 24) or (FLOAT, 32))) {
      throw new InvalidDataException(
        $"Format {encoding} with {bits} bits is not supported. Use 16 or 24 bits, or floating point with 32.");
    }

    if (data.IsEmpty ||
        data.Length % (channels * bits / 8) != 0) {
      throw new InvalidDataException("Its samples are missing or not complete.");
    }

    return new SoundData(channels, ReadSamples(data, bits));
  }

  private static ReadOnlySpan<byte> FindChunk(ReadOnlySpan<byte> file, ReadOnlySpan<byte> name) {
    var rest = file[HEADER..];
    while (rest.Length >= CHUNK_HEADER) {
      var size = BinaryPrimitives.ReadUInt32LittleEndian(rest[4..]);
      var content = rest[CHUNK_HEADER..];
      if (size > content.Length) { throw new InvalidDataException("It ends before its content."); }

      if (rest[..4].SequenceEqual(name)) { return content[..(int)size]; }

      // Chunks start at even positions.
      rest = content[Math.Min((int)size + (int)(size % 2), content.Length)..];
    }

    throw new InvalidDataException("It has no format or no samples.");
  }

  private static float[] ReadSamples(ReadOnlySpan<byte> data, int bits) {
    var samples = new float[data.Length / (bits / 8)];
    switch (bits) {
      case 16:
        for (var index = 0; index < samples.Length; index++)
          samples[index] = BinaryPrimitives.ReadInt16LittleEndian(data[(index * 2)..]) / 32768f;

        break;
      case 24:
        for (var index = 0; index < samples.Length; index++) {
          var bytes = data.Slice(index * 3, 3);
          samples[index] = (bytes[0] | bytes[1] << 8 | (sbyte)bytes[2] << 16) / 8388608f;
        }

        break;
      default:
        for (var index = 0; index < samples.Length; index++) {
          samples[index] = BinaryPrimitives.ReadSingleLittleEndian(data[(index * 4)..]);
          // One of these would silence everything that is mixed with it.
          if (!float.IsFinite(samples[index])) { throw new InvalidDataException("A sample is not a number."); }
        }

        break;
    }

    return samples;
  }
}
