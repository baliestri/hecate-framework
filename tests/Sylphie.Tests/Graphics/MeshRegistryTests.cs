// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class MeshRegistryTests {
  private readonly RenderFrame _frame = new();
  private readonly MeshRegistry<string> _registry = new();

  [Fact]
  public void FindsWhatWasAdded() {
    var (first, second) = (_registry.Add("first"), _registry.Add("second"));
    Assert.Equal(("first", "second"), (_registry[first], _registry[second]));
    Assert.Equal(["first", "second"], _registry.Values);
  }

  [Fact]
  public void ANumberNeverComesBack() {
    var seen = new HashSet<MeshId>();
    for (var round = 0; round < 100; round++) {
      var mesh = _registry.Add("mesh");
      Assert.True(seen.Add(mesh));
      Assert.Equal("mesh", _registry.Remove(mesh));
    }

    Assert.Equal(0, _registry.Count);
  }

  [Fact]
  public void RemovesAMeshOnlyOnce() {
    var (mesh, other) = (_registry.Add("mesh"), _registry.Add("other"));
    _registry.Remove(mesh);
    var error = Assert.Throws<ArgumentException>(() => _registry.Remove(mesh));
    Assert.Contains("mesh 0:", error.Message, StringComparison.Ordinal);
    Assert.Throws<ArgumentException>(() => _registry.Remove(new MeshId(-1)));
    Assert.Equal("other", _registry[other]);
  }

  [Fact]
  public void AcceptsAFrameWithMeshesThatExist() {
    _frame.AddInstance(_registry.Add("mesh"), default);
    _registry.Verify(_frame);
    _registry.Verify(new RenderFrame());
  }

  [Fact]
  public void RefusesAFrameWithAMeshThatWasRemoved() {
    var (mesh, other) = (_registry.Add("mesh"), _registry.Add("other"));
    _frame.AddInstance(other, default);
    _frame.AddInstance(mesh, new MeshInstance(Matrix4x4.Identity, Vector4.One));
    _registry.Remove(mesh);
    _registry.Add("another one"); // It does not take the place of the first.
    var error = Assert.Throws<ArgumentException>(() => _registry.Verify(_frame));
    Assert.Contains("mesh 0,", error.Message, StringComparison.Ordinal);
  }

  [Fact]
  public void RefusesAFrameWithALiquidWhoseMeshWasRemoved() {
    var mesh = _registry.Add("mesh");
    _frame.AddLiquid(mesh, Matrix4x4.Identity, new Liquid(Vector4.One));
    _registry.Verify(_frame);
    _registry.Remove(mesh);
    var error = Assert.Throws<ArgumentException>(() => _registry.Verify(_frame));
    Assert.Contains("mesh 0,", error.Message, StringComparison.Ordinal);
  }

  [Fact]
  public void RefusesAFrameWithAShadowWhoseMeshWasRemoved() {
    var mesh = _registry.Add("mesh");
    _frame.AddCaster(mesh, Matrix4x4.Identity);
    _registry.Verify(_frame);
    _registry.Remove(mesh);
    var error = Assert.Throws<ArgumentException>(() => _registry.Verify(_frame));
    Assert.Contains("mesh 0,", error.Message, StringComparison.Ordinal);
  }

  /// <summary>A frame that is used again only counts for what it draws now.</summary>
  [Fact]
  public void AcceptsAFrameThatNoLongerUsesTheMesh() {
    var (mesh, other) = (_registry.Add("mesh"), _registry.Add("other"));
    _frame.AddInstance(mesh, default);
    _registry.Remove(mesh);
    _frame.Clear();
    _frame.AddInstance(other, default);
    _registry.Verify(_frame);
  }

  [Fact]
  public void TheEndOfTheNumbersIsAnError() {
    var registry = new MeshRegistry<string>(int.MaxValue - 1);
    var last = registry.Add("last");
    Assert.Throws<OverflowException>(() => registry.Add("one more"));
    Assert.Throws<OverflowException>(() => registry.Add("one more"));
    Assert.Equal((1, "last"), (registry.Count, registry[last]));
  }
}
