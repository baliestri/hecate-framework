// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Sylphie.Input;
using Sylphie.UI.Elements;

namespace Sylphie.UI;

/// <summary>Creates the elements of a screen. Null children are ignored.</summary>
public static class Compose {
  /// <summary>One element below the other.</summary>
  public static Element Column(params IEnumerable<Element?> children)
    => Column(0, children);

  /// <summary>One element below the other, with space between them.</summary>
  public static Element Column(float spacing, params IEnumerable<Element?> children) {
    ArgumentOutOfRangeException.ThrowIfNegative(spacing);
    return new LinearElement(true, spacing, children);
  }

  /// <summary>One element beside the other.</summary>
  public static Element Row(params IEnumerable<Element?> children)
    => Row(0, children);

  /// <summary>One element beside the other, with space between them.</summary>
  public static Element Row(float spacing, params IEnumerable<Element?> children) {
    ArgumentOutOfRangeException.ThrowIfNegative(spacing);
    return new LinearElement(false, spacing, children);
  }

  /// <summary>Rows of elements in columns of the same width, with space between them.</summary>
  public static Element Grid(int columns, float spacing, params IEnumerable<Element?> children) {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columns);
    ArgumentOutOfRangeException.ThrowIfNegative(spacing);
    return new GridElement(columns, spacing, children);
  }

  /// <summary>Elements over each other, from back to front.</summary>
  public static Element Stack(params IEnumerable<Element?> children)
    => new StackElement(children);

  /// <summary>Empty space that takes what is left in a column or row.</summary>
  public static Element Spacer()
    => new SpacerElement().Grow();

  /// <summary>Text, which uses more lines when it does not fit in one.</summary>
  public static Element Text(Binding<string> text) {
    ArgumentNullException.ThrowIfNull(text);
    return new TextElement(text);
  }

  /// <summary>Text with parts in other colors and with images between the words.</summary>
  /// <param name="runs">
  ///   Parts, in order. A word may start in one and end in another. To change something, return another array.
  /// </param>
  public static Element RichText(Binding<TextRun[]> runs) {
    ArgumentNullException.ThrowIfNull(runs);
    return new RichTextElement(runs);
  }

  /// <summary>Image, which keeps its proportion in any size.</summary>
  public static Element Image(Binding<ImageFile> image) {
    ArgumentNullException.ThrowIfNull(image);
    return new ImageElement(image);
  }

  /// <summary>
  ///   What to press for an action, in the device that the player uses. It follows the device, the family of the
  ///   controller, and the bindings.
  /// </summary>
  /// <remarks>
  ///   The stack needs <see cref="ScreenStack.Prompts" />. While the action has no binding in the device, the element
  ///   takes no space.
  /// </remarks>
  /// <param name="action">Action of a map of the player.</param>
  /// <param name="layout">How to place the four buttons of a direction.</param>
  public static Element InputPrompt(InputAction action, PromptLayout layout = PromptLayout.Inline) {
    ArgumentNullException.ThrowIfNull(action);
    return new PromptElement(action, null, layout: layout);
  }

  /// <summary>What to press for an action, and a text after it. The text also leaves when there is nothing to press.</summary>
  /// <inheritdoc cref="InputPrompt" />
  /// <param name="text">What the action does.</param>
  /// <param name="action">Action of a map of the player.</param>
  public static Element InputHint(Binding<string> text, InputAction action) {
    ArgumentNullException.ThrowIfNull(action);
    return new PromptElement(action, null, Text(text).Align(Alignment.Left));
  }

  /// <summary>Everything that triggers an action in one device, for a screen where the player sees the controls.</summary>
  /// <inheritdoc cref="InputPrompt" />
  /// <param name="action">Action of a map of the player.</param>
  /// <param name="device">Device, whatever the one in use. A binding with parts of both appears whole in each one.</param>
  public static Element InputBindings(InputAction action, InputDevice device) {
    ArgumentNullException.ThrowIfNull(action);
    return new PromptElement(action, device);
  }

  /// <summary>Text that the player can press.</summary>
  /// <param name="text">Text at the center.</param>
  /// <param name="onClick">Runs when the player presses the button. It may open and close screens.</param>
  public static Element Button(Binding<string> text, Action onClick)
    => Button(Text(text).Align(Alignment.Center), onClick);

  /// <summary>Element that the player can press as a whole.</summary>
  /// <param name="content">What is inside.</param>
  /// <param name="onClick">Runs when the player presses the button. It may open and close screens.</param>
  public static Element Button(Element content, Action onClick) {
    ArgumentNullException.ThrowIfNull(content);
    ArgumentNullException.ThrowIfNull(onClick);
    return new ButtonElement(content, onClick);
  }

  /// <summary>Single line of text that the player edits while it has the focus. It fills the width.</summary>
  /// <param name="text">Text, from <see cref="Bind.TwoWay{T}(Sylphie.Core.Signal{T})" />.</param>
  /// <param name="maximumLength">Largest length that the player can write.</param>
  /// <param name="onSubmit">Runs when the player presses Enter. It may open and close screens.</param>
  public static Element TextField(TwoWayBinding<string> text, int maximumLength, Action? onSubmit = null) {
    ArgumentNullException.ThrowIfNull(text);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumLength);
    return new TextFieldElement(text, maximumLength, onSubmit);
  }

  /// <summary>
  ///   Value that the player changes by dragging, or with the left and right directions. It fills the width.
  /// </summary>
  /// <param name="value">Value. One outside the limits appears at the closest one, and the game keeps it as it is.</param>
  /// <param name="minimum">Value at the left.</param>
  /// <param name="maximum">Value at the right, which the player reaches even when the last step is shorter.</param>
  /// <param name="step">Distance between the values that the player can choose, from the minimum.</param>
  /// <param name="style">Look of the parts.</param>
  /// <param name="onCommit">
  ///   Runs once after the player finishes a change, such as by letting go. It may open and close screens.
  /// </param>
  /// <param name="navigation">What the left and right directions do.</param>
  /// <exception cref="ArgumentOutOfRangeException">
  ///   The step is not positive, the limits are not in order, or one of them is not finite.
  /// </exception>
  public static Element Slider(TwoWayBinding<float> value, float minimum, float maximum, float step,
    Binding<SliderStyle> style, Action? onCommit = null, ValueNavigation navigation = ValueNavigation.Direct) {
    ArgumentNullException.ThrowIfNull(value);
    ArgumentNullException.ThrowIfNull(style);
    if (!float.IsFinite(minimum)) { throw new ArgumentOutOfRangeException(nameof(minimum), minimum, null); }

    if (!float.IsFinite(maximum)) { throw new ArgumentOutOfRangeException(nameof(maximum), maximum, null); }

    if (!float.IsFinite(step)) { throw new ArgumentOutOfRangeException(nameof(step), step, null); }

    ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(minimum, maximum);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(step);
    return new SliderElement(value, StepRange.Create(minimum, maximum, step), style, onCommit, navigation);
  }

  /// <summary>Whole number that the player changes with two buttons, or with the left and right directions.</summary>
  /// <param name="value">Number. One outside the limits appears as the closest one, and the game keeps it as it is.</param>
  /// <param name="minimum">Smallest number.</param>
  /// <param name="maximum">Largest number, which the player reaches even when the last step is shorter.</param>
  /// <param name="step">Distance between the numbers that the player can choose, from the minimum.</param>
  /// <param name="style">Look of the parts.</param>
  /// <param name="onCommit">
  ///   Runs once after the player finishes a change, such as by letting go. It may open and close screens.
  /// </param>
  /// <param name="navigation">What the left and right directions do.</param>
  /// <exception cref="ArgumentOutOfRangeException">The step is not positive, or the limits are not in order.</exception>
  public static Element Stepper(TwoWayBinding<int> value, int minimum, int maximum, int step,
    Binding<StepperStyle> style, Action? onCommit = null, ValueNavigation navigation = ValueNavigation.Direct) {
    ArgumentNullException.ThrowIfNull(value);
    ArgumentNullException.ThrowIfNull(style);
    ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(minimum, maximum);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(step);
    return new StepperElement(value, new StepRange(minimum, maximum, step), style, onCommit, navigation);
  }

  /// <summary>Choice between on and off, which changes when the player presses it.</summary>
  /// <param name="value">Whether it is on, which is also when it is <see cref="Style.Selected" />.</param>
  /// <param name="style">Look of the parts.</param>
  public static Element Toggle(TwoWayBinding<bool> value, Binding<ToggleStyle> style) {
    ArgumentNullException.ThrowIfNull(value);
    ArgumentNullException.ThrowIfNull(style);
    return new ToggleElement(value, style);
  }

  /// <summary>Bar that shows how much of something there is. The player does not change it.</summary>
  /// <remarks>
  ///   One that grows to a side fills the width, and one that grows up or down fills the height.
  ///   A clockwise one covers the whole element, so it needs a width and a height.
  /// </remarks>
  /// <param name="value">From 0 to 1. What is outside appears at the closest one.</param>
  /// <param name="style">Look of the parts.</param>
  /// <param name="direction">Where the bar grows to.</param>
  public static Element Progress(Binding<float> value, Binding<ProgressStyle> style,
    FillDirection direction = FillDirection.Right) {
    ArgumentNullException.ThrowIfNull(value);
    ArgumentNullException.ThrowIfNull(style);
    return new ProgressElement(value, style, direction);
  }

  /// <summary>Shows a part of a content that is taller than the space. The wheel and the focus move it.</summary>
  /// <remarks>Without a height or <see cref="Element.Grow" /> in a column, it shows everything.</remarks>
  /// <param name="content">Element to show.</param>
  /// <param name="motion">How the content slides to a new place, or null to go at once.</param>
  public static Element Scroll(Element content, Motion? motion = null) {
    ArgumentNullException.ThrowIfNull(content);
    return new ScrollElement(content, motion);
  }

  /// <summary>Element whose bottom center stays at a point of the window, such as a name over a character.</summary>
  /// <remarks>It never leaves the window and takes no space, so it belongs in a <see cref="Stack" />.</remarks>
  /// <param name="point">Point in pixels of the window, or null to hide the element.</param>
  /// <param name="child">Element to place.</param>
  public static Element At(Binding<Vector2?> point, Element child) {
    ArgumentNullException.ThrowIfNull(point);
    ArgumentNullException.ThrowIfNull(child);
    return new PointElement(point, child);
  }

  /// <summary>Content that exists while a condition, which must read a signal, is true.</summary>
  /// <param name="condition">Read again when one of its signals changes.</param>
  /// <param name="content">Composes the content each time that the condition becomes true.</param>
  public static Element When(Func<bool> condition, Func<Element> content)
    => When(Bind.OneWay(condition), content);

  /// <summary>Content that exists while a binding is true.</summary>
  public static Element When(Binding<bool> condition, Func<Element> content) {
    ArgumentNullException.ThrowIfNull(condition);
    ArgumentNullException.ThrowIfNull(content);
    return new WhenElement(condition, content);
  }

  /// <summary>One element for each item of a list, which must read a signal.</summary>
  /// <param name="items">Read again when one of its signals changes.</param>
  /// <param name="key">
  ///   Tells which item is which. An element stays while there is an equal item with its key, even in another position.
  /// </param>
  /// <param name="template">Composes the element of an item.</param>
  public static Element ForEach<TItem, TKey>(Func<IEnumerable<TItem>> items, Func<TItem, TKey> key,
    Func<TItem, Element> template) where TKey : notnull
    => ForEach(Bind.OneWay(items), key, template);

  /// <summary>One element for each item of a binding.</summary>
  /// <inheritdoc cref="ForEach{TItem,TKey}(Func{IEnumerable{TItem}},Func{TItem,TKey},Func{TItem,Element})" />
  [SuppressMessage("ReSharper", "MemberCanBePrivate.Global",
    Justification = "The overload for a binding, as other methods of Compose have.")]
  public static Element ForEach<TItem, TKey>(Binding<IEnumerable<TItem>> items, Func<TItem, TKey> key,
    Func<TItem, Element> template) where TKey : notnull {
    ArgumentNullException.ThrowIfNull(items);
    ArgumentNullException.ThrowIfNull(key);
    ArgumentNullException.ThrowIfNull(template);
    return new ForEachElement<TItem, TKey>(items, key, template);
  }
}
