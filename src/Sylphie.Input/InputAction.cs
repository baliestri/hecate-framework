// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Input;

/// <summary>Something that the player can do, whatever the key or button.</summary>
public abstract class InputAction {
  private protected InputAction(ActionMap map, string name)
    => (Map, Name) = (map, name);

  /// <summary>Map where the action was declared.</summary>
  public ActionMap Map { get; }

  /// <summary>Name in the map. It is part of the files of the players, so changing it loses their choices.</summary>
  public string Name { get; }

  /// <summary>Returns the name with the one of the map, such as "Room/Wave".</summary>
  public override string ToString()
    => $"{Map.Name}/{Name}";
}
