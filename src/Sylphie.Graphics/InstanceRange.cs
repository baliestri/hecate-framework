// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Position of a mesh's instances inside the instance buffer.</summary>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct InstanceRange(MeshId Mesh, uint First, uint Count);
