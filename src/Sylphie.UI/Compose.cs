// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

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
}
