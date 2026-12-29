// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Graphics;

/// <summary>Identifies an image sent to the renderer for the scene. It is not the image of the overlay.</summary>
public readonly record struct ImageId(int Index);
