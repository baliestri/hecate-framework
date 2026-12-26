// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.Assets;

/// <summary>Node of a model. Parent and Mesh are indices, or null when absent.</summary>
public sealed record ModelNode(string Name, int? Parent, Matrix4x4 Local, Matrix4x4 World, int? Mesh);
