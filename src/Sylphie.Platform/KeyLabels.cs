// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;
using Sylphie.Input;

namespace Sylphie.Platform;

/// <summary>Names of the keys that type a character, which depend on the layout of the keyboard.</summary>
/// <remarks>
///   SDL reads the layout with <c>ToUnicode</c>, which adds the accent of a dead key that was pressed before. Windows
///   shares that accent between processes, so while another one also reads the layout, SDL may keep "í" for the key I
///   and U+FFFD for the key R. The functions used here do not depend on what was pressed.
/// </remarks>
internal static partial class KeyLabels {
  private const uint SCAN_CODE_TO_VIRTUAL_KEY = 1;
  private const uint VIRTUAL_KEY_TO_CHARACTER = 2;
  private const int SHIFT = 0x100;

  /// <summary>Last of the Latin letters with accents. The letters of other alphabets come after it.</summary>
  private const char LAST_LATIN = '\u024F';

  /// <summary>What Windows calls the position of each key that types a character.</summary>
  internal static IReadOnlyDictionary<Key, uint> ScanCodes { get; } = new Dictionary<Key, uint> {
    [Key.Digit1] = 0x02,
    [Key.Digit2] = 0x03,
    [Key.Digit3] = 0x04,
    [Key.Digit4] = 0x05,
    [Key.Digit5] = 0x06,
    [Key.Digit6] = 0x07,
    [Key.Digit7] = 0x08,
    [Key.Digit8] = 0x09,
    [Key.Digit9] = 0x0A,
    [Key.Digit0] = 0x0B,
    [Key.Minus] = 0x0C,
    [Key.Equals] = 0x0D,
    [Key.Q] = 0x10,
    [Key.W] = 0x11,
    [Key.E] = 0x12,
    [Key.R] = 0x13,
    [Key.T] = 0x14,
    [Key.Y] = 0x15,
    [Key.U] = 0x16,
    [Key.I] = 0x17,
    [Key.O] = 0x18,
    [Key.P] = 0x19,
    [Key.LeftBracket] = 0x1A,
    [Key.RightBracket] = 0x1B,
    [Key.A] = 0x1E,
    [Key.S] = 0x1F,
    [Key.D] = 0x20,
    [Key.F] = 0x21,
    [Key.G] = 0x22,
    [Key.H] = 0x23,
    [Key.J] = 0x24,
    [Key.K] = 0x25,
    [Key.L] = 0x26,
    [Key.Semicolon] = 0x27,
    [Key.Apostrophe] = 0x28,
    [Key.Grave] = 0x29,
    [Key.Backslash] = 0x2B,
    [Key.Z] = 0x2C,
    [Key.X] = 0x2D,
    [Key.C] = 0x2E,
    [Key.V] = 0x2F,
    [Key.B] = 0x30,
    [Key.N] = 0x31,
    [Key.M] = 0x32,
    [Key.Comma] = 0x33,
    [Key.Period] = 0x34,
    [Key.Slash] = 0x35,
    [Key.IntlBackslash] = 0x56,
    [Key.IntlRo] = 0x73
  };

  /// <summary>Returns what a key types, as a capital if the same key types it, or zero if it types nothing.</summary>
  internal static char GetCharacter(uint scanCode) {
    var virtualKey = MapVirtualKey(scanCode, SCAN_CODE_TO_VIRTUAL_KEY);
    // The highest bit, which marks an accent, is lost here.
    var character = (char)MapVirtualKey(virtualKey, VIRTUAL_KEY_TO_CHARACTER);
    var capital = char.ToUpperInvariant(character);
    return VkKeyScan(capital) == (virtualKey | SHIFT) ? capital : character;
  }

  /// <summary>Returns the label of a key, given what Windows says that it types and its name in SDL.</summary>
  internal static string Get(char character, string? name) {
    if (character == '\0') { return name ?? ""; }

    // For the keys from A to Z, Windows may give the Latin letter even if the layout has another alphabet.
    return char.IsAsciiLetterUpper(character) && name is [> LAST_LATIN and not '\uFFFD']
      ? name.ToUpperInvariant()
      : character.ToString();
  }

  [LibraryImport("user32", EntryPoint = "MapVirtualKeyW")]
  [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
  private static partial uint MapVirtualKey(uint code, uint type);

  [LibraryImport("user32", EntryPoint = "VkKeyScanW")]
  [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
  private static partial short VkKeyScan(ushort character);
}
