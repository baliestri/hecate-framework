// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Network;

/// <summary>Something that happened to a connection. Message is present only when the kind says so.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="Connection">Where it happened.</param>
/// <param name="Message">What arrived, or null when the event is not a message.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct NetworkEvent(NetworkEventKind Kind, Connection Connection, IMessage? Message = null);
