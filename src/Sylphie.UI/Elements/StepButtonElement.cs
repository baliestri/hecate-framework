// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI.Elements;

/// <summary>Button of a stepper, only for the pointer. The focus goes to the stepper as a whole.</summary>
/// <param name="direction">1 to go to the maximum, or -1 to the minimum.</param>
/// <param name="label">What is inside.</param>
internal sealed class StepButtonElement(int direction, Element label) : StackElement([label]) {
  internal override bool IsControl => true;

  internal override Element FocusTarget => Parent!;

  internal int Direction => direction;

  internal override void CollectControls(List<Element> controls) { }
}
