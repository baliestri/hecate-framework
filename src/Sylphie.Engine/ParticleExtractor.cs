// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Graphics;
using Sylphie.Particles;

namespace Sylphie.Engine;

/// <summary>Copies particles to the frame that will be rendered.</summary>
public static class ParticleExtractor {
  /// <summary>Adds one billboard for each particle alive.</summary>
  /// <param name="emitter">Emitter that has the particles.</param>
  /// <param name="frame">Frame to add them to.</param>
  /// <param name="image">
  ///   Image that has the <see cref="ParticleEffect.Source" /> of the effect, or null for the color alone.
  /// </param>
  public static void Extract(ParticleEmitter emitter, RenderFrame frame, ImageId? image = null) {
    ArgumentNullException.ThrowIfNull(emitter);
    ArgumentNullException.ThrowIfNull(frame);
    var effect = emitter.Effect;
    var lighting = effect.Lighting is ParticleLighting.Unlit ? BillboardLighting.Unlit : BillboardLighting.Ambient;
    foreach (ref readonly var particle in emitter.Particles)
      frame.AddBillboard(new Billboard(particle.Position, particle.Size, particle.Color) {
        Rotation = particle.Rotation, Image = image, Source = effect.Source, Emission = particle.Emission,
        Lighting = lighting, IsAdditive = effect.IsAdditive
      });
  }
}
