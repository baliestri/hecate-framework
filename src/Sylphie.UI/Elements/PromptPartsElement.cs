// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Sylphie.UI.Elements;

/// <summary>Keys, buttons, and signs of an action, which change with the player and with what they use.</summary>
internal sealed class PromptPartsElement : FragmentElement {
  private readonly InputAction _action;
  private readonly InputDevice? _device;
  private readonly PromptLayout _layout;
  private List<PromptPiece> _pieces = [];

  internal PromptPartsElement(InputAction action, InputDevice? device, PromptLayout layout) {
    (_action, _device, _layout) = (action, device, layout);
    AddSlot(Bind.EachFrame(ReadVersion), _ => Refresh());
  }

  internal bool IsEmpty => _pieces.Count == 0;

  private protected override void DetachChildren() {
    base.DetachChildren();
    _pieces = [];
  }

  private int ReadVersion() {
    var prompts = Screen!.Prompts;
    return prompts.Settings is null
      ? throw new InvalidOperationException(
        $"The screen shows the buttons of '{_action}', but its stack has no {nameof(ScreenStack.Prompts)}.")
      : prompts.Version;
  }

  private void Refresh() {
    var pieces = PromptReader.Read(Screen!.Prompts, _action, _device);
    if (pieces.SequenceEqual(_pieces)) { return; }

    _pieces = pieces;
    Element[] parts = [.. pieces.Select(Compose)];
    Replace(IsCross(pieces) ? [Cross(parts)] : [.. parts]);
  }

  /// <summary>Whether the pieces are the four directions, each with a single button.</summary>
  private bool IsCross(List<PromptPiece> pieces)
    => _layout == PromptLayout.Spatial && _action is StickAction && pieces.Count == 4 &&
       pieces.TrueForAll(piece => piece.Look is not null);

  /// <summary>The pieces come in the order up, left, down, and right.</summary>
  private Element Cross(Element[] parts) {
    var spacing = Screen!.Prompts.Settings!.Spacing;
    return UI.Compose.Column(spacing, UI.Compose.Row(parts[0]).Align(Alignment.Top),
      UI.Compose.Row(spacing, parts[1..])).Align(Alignment.Left);
  }

  private static Element Compose(PromptPiece piece) {
    var content = piece switch {
      { Symbol: { } symbol, Look: { } look } => new SymbolElement(symbol, look),
      var _ => UI.Compose.Text(piece.Text).Align(Alignment.Center)
    };
    return piece switch {
      { Look: null } => content.Align(Alignment.Left),
      { Symbol.IsWhole: true } => content.Align(Alignment.Left),
      { Look: { } look } => new CapElement(content, piece.Symbol is not null).Style(look).Align(Alignment.Left)
    };
  }
}
