// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Everything the renderer needs for one frame. Reused between frames.</summary>
public sealed class RenderFrame {
  public const int MAXIMUM_LIGHTS = 8;
  private readonly List<PointLight> _lights = [];
  private readonly SortedDictionary<int, List<MeshInstance>> _meshes = [];
  private readonly List<OverlayQuad> _overlay = [];

  public Matrix4x4 View { get; set; } = Matrix4x4.Identity;
  public Matrix4x4 Projection { get; set; } = Matrix4x4.Identity;

  /// <summary>Unit vector from the scene to the sun.</summary>
  public Vector3 SunDirection { get; set; } = Vector3.Normalize(new Vector3(0.35f, 0.85f, 0.4f));

  public Vector3 SunColor { get; set; } = new(1.6f, 1.25f, 0.9f);
  public Vector3 AmbientSky { get; set; } = new(0.42f, 0.44f, 0.58f);
  public Vector3 AmbientGround { get; set; } = new(0.3f, 0.21f, 0.16f);
  public IReadOnlyList<PointLight> Lights => _lights;

  /// <summary>Meshes with at least one instance in this frame, in a stable order.</summary>
  public IEnumerable<MeshId> Meshes => _meshes.Where(pair => pair.Value.Count > 0).Select(pair => new MeshId(pair.Key));

  /// <summary>Rectangles drawn over the scene, from back to front.</summary>
  public ReadOnlySpan<OverlayQuad> Overlay => CollectionsMarshal.AsSpan(_overlay);

  public ReadOnlySpan<MeshInstance> GetInstances(MeshId mesh)
    => _meshes.TryGetValue(mesh.Index, out var instances) ? CollectionsMarshal.AsSpan(instances) : [];

  public void AddInstance(MeshId mesh, in MeshInstance instance) {
    if (!_meshes.TryGetValue(mesh.Index, out var instances)) { _meshes.Add(mesh.Index, instances = []); }

    instances.Add(instance);
  }

  public void AddLight(in PointLight light) {
    if (_lights.Count == MAXIMUM_LIGHTS) {
      throw new InvalidOperationException($"A frame supports at most {MAXIMUM_LIGHTS} point lights.");
    }

    _lights.Add(light);
  }

  public void AddOverlay(in OverlayQuad quad)
    => _overlay.Add(quad);

  /// <summary>Removes instances, lights and overlay, keeping their memory.</summary>
  public void Clear() {
    _lights.Clear();
    _overlay.Clear();
    foreach (var instances in _meshes.Values) instances.Clear();
  }
}
