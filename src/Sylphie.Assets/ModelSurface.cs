// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;
using SharpGLTF.Schema2;

namespace Sylphie.Assets;

/// <summary>How the material of a model shows an image. A mesh has only one of them.</summary>
/// <param name="Image">Index of the image in the file.</param>
/// <param name="Filter">How the image is stretched.</param>
/// <param name="Cutoff">Least alpha of the image that appears, or null when the alpha is ignored.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct ModelSurface(int Image, ImageFilter Filter, float? Cutoff) {
  /// <summary>Reads what a material does with its image, or null when it has none.</summary>
  /// <exception cref="InvalidDataException">It uses something not supported.</exception>
  internal static ModelSurface? Read(Material? material) {
    if (material?.FindChannel("BaseColor") is not { Texture: { } texture } channel) { return null; }

    if (material.Alpha is AlphaMode.BLEND) {
      throw Refuse(material, "blends its image with what is behind it, which is not supported. Use a mask");
    }

    if (channel.TextureTransform is not null) {
      throw Refuse(material, "transforms its image, which is not supported. Change the coordinates of the vertices");
    }

    if (texture.Sampler is { } sampler &&
        (sampler.WrapS is not TextureWrapMode.REPEAT || sampler.WrapT is not TextureWrapMode.REPEAT)) {
      throw Refuse(material, "mirrors its image or stops at its edges, which is not supported. Let the image repeat");
    }

    var image = texture.PrimaryImage ?? throw Refuse(material, "has a texture without an image");
    // The filter to reduce the image usually asks for smaller versions of it, which do not exist here.
    var filter = texture.Sampler?.MagFilter is TextureInterpolationFilter.NEAREST
      ? ImageFilter.Nearest
      : ImageFilter.Linear;
    return new ModelSurface(image.LogicalIndex, filter,
      material.Alpha is AlphaMode.MASK ? GetCutoff(material.AlphaCutoff, channel.Color.W) : null);
  }

  /// <summary>Returns the name of a material, for the message of an error.</summary>
  internal static string GetName(Material material)
    => material.Name ?? $"Material{material.LogicalIndex}";

  /// <summary>Returns what is different in two surfaces, for the message of an error.</summary>
  internal static string Compare(ModelSurface? first, ModelSurface? second)
    => (first, second) switch {
      (null, var _) or (var _, null) => "materials with and without an image",
      var (one, other) when one.Value.Image != other.Value.Image => "more than one image",
      var (one, other) when one.Value.Filter != other.Value.Filter => "an image with two filters",
      var _ => "an image with two masks, or with and without one"
    };

  /// <summary>Returns the limit for the alpha of the image alone, which the file multiplies by the one of the material.</summary>
  private static float GetCutoff(float cutoff, float alpha)
    => alpha > 0 ? cutoff / alpha : cutoff > 0 ? float.PositiveInfinity : 0;

  /// <summary>Returns the error for a material that uses something not supported.</summary>
  internal static InvalidDataException Refuse(Material material, string reason)
    => new($"Material '{GetName(material)}' {reason}.");
}
