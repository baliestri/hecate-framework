// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Sylphie.UI.Elements;

/// <summary>Keys, buttons, and signs of an action, which change with the player and with what they use.</summary>
internal sealed class PromptPartsElement : FragmentElement {
  private readonly InputAction _action;
  private readonly InputDevice? _device;
  private List<PromptPiece> _pieces = [];

  internal PromptPartsElement(InputAction action, InputDevice? device) {
    (_action, _device) = (action, device);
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
    Replace([.. pieces.Select(Compose)]);
  }

  private static Element Compose(PromptPiece piece) {
    var content = piece switch {
      { Symbol: { } symbol, Look: { } look } => new SymbolElement(symbol, look),
      var _ => UI.Compose.Text(piece.Text).Align(Alignment.Center)
    };
    return piece switch {
      { Look: null } => content.Align(Alignment.Left),
      { Symbol.IsMask: false } => content.Align(Alignment.Left),
      { Look: { } look } => new CapElement(content, piece.Symbol is not null).Style(look).Align(Alignment.Left)
    };
  }
}
