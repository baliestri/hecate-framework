// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Graphics;

namespace Prototype.Liquids;

/// <summary>Images of the showcase, which stand on the ground or float.</summary>
/// <param name="Bird">The one of <see cref="Shapes.CreateBird" />.</param>
/// <param name="Reeds">The one of <see cref="Shapes.CreateReeds" />.</param>
/// <param name="Puff">The one of <see cref="Shapes.CreatePuff" />.</param>
public sealed record StageImages(ImageId Bird, ImageId Reeds, ImageId Puff);
