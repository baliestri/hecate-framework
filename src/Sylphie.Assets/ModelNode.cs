// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.Assets;

/// <summary>Node of a model. Parent and Mesh are indices, or null when absent.</summary>
/// <param name="Name">Name in the file.</param>
/// <param name="Parent">Index of the parent, or null at the top.</param>
/// <param name="Local">Matrix relative to the parent.</param>
/// <param name="World">Matrix relative to the model.</param>
/// <param name="Mesh">Index of the mesh, or null when the node shows nothing.</param>
public sealed record ModelNode(string Name, int? Parent, Matrix4x4 Local, Matrix4x4 World, int? Mesh);
