// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.UI;

namespace Prototype.Interface;

/// <summary>Two shelves whose pieces the player carries, with the mouse or with the controller.</summary>
/// <param name="screens">Screens of the showcase, which know what is being carried.</param>
public sealed class DragPage(ScreenStack screens) {
  private const float SLOT_SIZE = 140;
  private const float PICTURE = 116;

  /// <summary>Where the pieces are.</summary>
  public Shelves Shelves { get; } = new();

  /// <summary>Composes the page.</summary>
  public Element ComposePage()
    => Compose.Column(20, Compose.Text("Drag").Style(ShowcaseTheme.Title),
      Compose.Text("Drag a piece to another place, or take it with X on a controller, and leave it with X")
        .Style(ShowcaseTheme.Caption),
      ComposeShelf(0), ComposeShelf(Shelves.COLUMNS),
      Compose.Text("Dropped anywhere else, a piece goes back. A press sends it to the other shelf")
        .Style(ShowcaseTheme.Caption));

  private Element ComposeShelf(int start)
    => Compose.Row(12, Enumerable.Range(start, Shelves.COLUMNS).Select(ComposeSlot)).Style(ShowcaseTheme.Well)
      .Align(Alignment.Left);

  private Element ComposeSlot(int slot)
    => Compose.Button(
        Compose.Stack(Compose.When(Bind.EachFrame(() => Find(slot) is not null && !IsCarried(slot)),
          () => Compose.Image(Bind.OneWay(() => ShapePictures.Get(Shelves[slot] ?? default))))),
        () => Shelves.Send(slot)).Width(SLOT_SIZE).Height(SLOT_SIZE).Style(ShowcaseTheme.Slot)
      .Drag(() => Find(slot), ComposeCarried)
      .Drop<ShelfPiece>(piece => piece.Slot != slot, piece => Shelves.Swap(piece.Slot, slot));

  private static Element ComposeCarried(ShelfPiece piece)
    => Compose.Image(ShapePictures.Get(piece.Shape)).Width(PICTURE).Height(PICTURE);

  private ShelfPiece? Find(int slot)
    => Shelves[slot] is { } shape ? new ShelfPiece(slot, shape) : null;

  private bool IsCarried(int slot)
    => screens.Dragged is ShelfPiece piece && piece.Slot == slot;
}
