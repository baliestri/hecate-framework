// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Assets;

/// <summary>Music in memory, compressed as in its file. Each reader decodes it little by little.</summary>
public sealed class MusicData {
  private readonly byte[] _file;

  internal MusicData(byte[] file)
    => _file = file;

  /// <summary>Starts to read the music from its first frame. The same music can have many readers.</summary>
  public MusicReader Open()
    => new(_file);
}
