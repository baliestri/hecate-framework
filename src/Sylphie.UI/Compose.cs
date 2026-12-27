// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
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

  /// <summary>Image, which keeps its proportion in any size.</summary>
  public static Element Image(Binding<ImageFile> image) {
    ArgumentNullException.ThrowIfNull(image);
    return new ImageElement(image);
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
  public static Element ForEach<TItem, TKey>(Binding<IEnumerable<TItem>> items, Func<TItem, TKey> key,
    Func<TItem, Element> template) where TKey : notnull {
    ArgumentNullException.ThrowIfNull(items);
    ArgumentNullException.ThrowIfNull(key);
    ArgumentNullException.ThrowIfNull(template);
    return new ForEachElement<TItem, TKey>(items, key, template);
  }
}
