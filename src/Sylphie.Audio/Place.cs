// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.CompilerServices;

namespace Sylphie.Audio;

/// <summary>Points of the scene. One that is not finite would silence everything that is mixed with it.</summary>
internal static class Place {
  internal static Vector3 Check(Vector3 place, [CallerArgumentExpression(nameof(place))] string? name = null)
    => float.IsFinite(place.X) && float.IsFinite(place.Y) && float.IsFinite(place.Z)
      ? place
      : throw new ArgumentOutOfRangeException(name, place, "Its coordinates must be numbers.");
}
