// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Particles;

/// <summary>What a particle got when it was born. The rest is calculated from its age.</summary>
[StructLayout(LayoutKind.Auto)]
internal struct ParticleBirth {
  /// <summary>Moment, in the time of the emitter.</summary>
  internal double Moment;

  /// <summary>Moment from which it is dead.</summary>
  internal double Death;

  /// <summary>Seconds between the two.</summary>
  internal float Lifetime;

  /// <summary>Where it was born: in the world, or in the emitter when the effect is local.</summary>
  internal Vector3 Origin;

  /// <summary>Meters that it goes for each meter of its speed, in the same space.</summary>
  internal Vector3 Direction;

  internal float Speed;
  internal float Size;
  internal float Rotation;
  internal float Spin;
}
