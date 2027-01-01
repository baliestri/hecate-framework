// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using SharpGLTF.Schema2;

namespace Sylphie.Assets;

/// <summary>Reads models from binary glTF files.</summary>
public static class ModelLoader {
  /// <summary>Loads a model with its animations.</summary>
  /// <exception cref="AssetException">The file is missing, is not valid, or uses something not supported.</exception>
  public static ModelData Load(string path)
    => Read(AssetFile.Read(path, "model"), path);

  /// <summary>Reads a model that is already in memory.</summary>
  /// <param name="content">Whole content of the file, which does not change.</param>
  /// <param name="name">Name of the file, for the message of an error.</param>
  /// <exception cref="AssetException">The content is not valid, or uses something not supported.</exception>
  public static ModelData Read(byte[] content, string name) {
    ArgumentNullException.ThrowIfNull(content);
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    try {
      var root = ModelRoot.ParseGLB(content);
      var images = new ModelImageList(root);
      return new ModelData(
        [.. root.LogicalNodes.Select(ReadNode)], [.. root.LogicalMeshes.Select(mesh => ReadMesh(mesh, images))],
        [.. root.LogicalAnimations.Select(ReadAnimation)]) { Images = images.Images };
    }
    catch (Exception error) when (error is not OutOfMemoryException) {
      throw new AssetException($"Cannot load model '{name}': {error.Message}", error);
    }
  }

  private static ModelNode ReadNode(Node node)
    => new(node.Name ?? $"Node{node.LogicalIndex}", node.VisualParent?.LogicalIndex, node.LocalMatrix, node.WorldMatrix,
      node.Mesh?.LogicalIndex);

  private static AnimationData ReadAnimation(Animation animation)
    => new(animation.Name ?? $"Animation{animation.LogicalIndex}", animation.Duration,
      [.. animation.Channels.GroupBy(channel => channel.TargetNode.LogicalIndex).Select(ReadTrack)]);

  private static AnimationTrack ReadTrack(IGrouping<int, AnimationChannel> channels) {
    var translations = channels.Select(channel => channel.GetTranslationSampler()).FirstOrDefault(IsPresent);
    var rotations = channels.Select(channel => channel.GetRotationSampler()).FirstOrDefault(IsPresent);
    return new AnimationTrack(channels.Key, ReadKeys(translations), ReadKeys(rotations));
  }

  private static bool IsPresent<T>(IAnimationSampler<T>? sampler)
    => sampler is not null;

  /// <summary>Reads linear keys. A stepped curve is accepted only while its value never changes.</summary>
  private static Keyframe<T>[] ReadKeys<T>(IAnimationSampler<T>? sampler) where T : struct {
    if (sampler is null) { return []; }

    if (sampler.InterpolationMode == AnimationInterpolationMode.CUBICSPLINE) {
      throw new InvalidDataException("Cubic animation curves are not supported.");
    }

    var keys = sampler.GetLinearKeys().Select(key => new Keyframe<T>(key.Key, key.Value)).ToArray();
    if (sampler.InterpolationMode == AnimationInterpolationMode.STEP &&
        keys.Any(key => !key.Value.Equals(keys[0].Value))) {
      throw new InvalidDataException("Stepped animation curves are not supported.");
    }

    return keys;
  }

  private static MeshData ReadMesh(Mesh mesh, ModelImageList images) {
    var surface = ReadSurface(mesh);
    var vertices = new List<MeshVertex>();
    var indices = new List<uint>();
    foreach (var primitive in mesh.Primitives) {
      var positions = primitive.GetVertexAccessor("POSITION")?.AsVector3Array()
                      ?? throw new InvalidDataException($"Mesh '{mesh.Name}' has no positions.");
      var normals = primitive.GetVertexAccessor("NORMAL")?.AsVector3Array()
                    ?? throw new InvalidDataException($"Mesh '{mesh.Name}' has no normals.");
      var coordinates = surface is null ? null : ReadCoordinates(primitive);
      var color = ReadColor(primitive.Material);
      var colors = ReadColors(primitive, surface);
      var offset = (uint)vertices.Count;
      for (var index = 0; index < positions.Count; index++)
        vertices.Add(new MeshVertex(positions[index], normals[index], color * (colors?[index] ?? Vector4.One)) {
          TextureCoordinate = coordinates?[index] ?? Vector2.Zero
        });

      foreach (var (first, second, third) in primitive.GetTriangleIndices()) {
        indices.Add(offset + (uint)first);
        indices.Add(offset + (uint)second);
        indices.Add(offset + (uint)third);
      }
    }

    return new MeshData(GetName(mesh), [.. vertices], [.. indices]) {
      Image = surface is { } shown ? images.Add(shown, mesh.Primitives[0].Material) : null,
      AlphaCutoff = surface?.Cutoff
    };
  }

  private static string GetName(Mesh mesh)
    => mesh.Name ?? $"Mesh{mesh.LogicalIndex}";

  /// <summary>Returns how the mesh shows its image, which has to be the same in all of its materials.</summary>
  private static ModelSurface? ReadSurface(Mesh mesh) {
    var surfaces = mesh.Primitives.Select(primitive => ModelSurface.Read(primitive.Material)).Distinct().ToArray();
    return surfaces.Length < 2
      ? surfaces.FirstOrDefault()
      : throw new InvalidDataException(
        $"Mesh '{GetName(mesh)}' has {ModelSurface.Compare(surfaces[0], surfaces[1])}. Divide it into one object for each.");
  }

  private static IList<Vector2> ReadCoordinates(MeshPrimitive primitive) {
    var name = $"TEXCOORD_{primitive.Material.FindChannel("BaseColor")?.TextureCoordinate ?? 0}";
    return primitive.GetVertexAccessor(name)?.AsVector2Array() ??
           throw new InvalidDataException($"Mesh '{GetName(primitive.LogicalParent)}' has an image, but no {name}.");
  }

  /// <summary>
  ///   Returns what multiplies the color of the material in each vertex, or null when the file has nothing. The W is 1,
  ///   because in a vertex it is the emission.
  /// </summary>
  private static Vector4[]? ReadColors(MeshPrimitive primitive, ModelSurface? surface) {
    if (primitive.GetVertexAccessor("COLOR_0")?.AsColorArray() is not { } colors) { return null; }

    // The mask of a mesh is one limit for the alpha of its image, which a vertex cannot change.
    return surface?.Cutoff is null || colors.All(color => color.W >= 1)
      ? [.. colors.Select(color => Vector4.Clamp(color, Vector4.Zero, Vector4.One) with { W = 1 })]
      : throw ModelSurface.Refuse(primitive.Material,
        "has a mask in a mesh whose vertices have alpha, which is not supported. Leave it only in the image");
  }

  /// <summary>Reads the color of a material, with its emission in the W.</summary>
  private static Vector4 ReadColor(Material? material) {
    if (material is null) { return new Vector4(1, 1, 1, 0); }

    var color = material.FindChannel("BaseColor")?.Color ?? Vector4.One;
    var emission = 0f;
    if (material.FindChannel("Emissive") is { } channel) {
      var tint = channel.Color;
      emission = MathF.Max(tint.X, MathF.Max(tint.Y, tint.Z)) * channel.GetFactor("EmissiveStrength");
    }

    return color with { W = emission };
  }
}
