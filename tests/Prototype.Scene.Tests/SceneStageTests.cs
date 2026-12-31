// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Prototype.Scene.Tests;

public sealed class SceneStageTests : IDisposable {
  private const float ASPECT = 16f / 9;

  private readonly OrbitCamera _camera = new();
  private readonly TestScene _scene = new();
  private readonly SceneStage _stage;

  public SceneStageTests()
    => _stage = new SceneStage(_scene.World, _scene.Model);

  public void Dispose()
    => _scene.Dispose();

  [Theory]
  [InlineData(0, false)]
  [InlineData(1, false)]
  [InlineData(3, false)]
  [InlineData(0, true)]
  [InlineData(1, true)]
  [InlineData(3, true)]
  public void FindsTheGroundWhereverTheCameraIs(int turns, bool hasPerspective) {
    var camera = Create(hasPerspective);
    camera.Turn(turns);
    camera.Update(turns * OrbitCamera.TURN_SECONDS);
    var expected = new Vector3(2.5f, 0, -3);
    var found = SceneStage.FindGround(camera, camera.Project(expected, ASPECT)!.Value, ASPECT);
    Assert.True(Vector3.Distance(expected, found!.Value) < 1e-3f, $"Found {found}.");
  }

  [Fact]
  public void ThereIsNoGroundWhereThePlanesCutIt() {
    var camera = new PerspectiveCamera();
    camera.CustomPlanes = new ClipPlanes(1, camera.Distance + 1);
    Assert.NotNull(SceneStage.FindGround(camera, new Vector2(0.5f), ASPECT));
    camera.CustomPlanes = new ClipPlanes(1, camera.Distance - 1);
    Assert.Null(SceneStage.FindGround(camera, new Vector2(0.5f), ASPECT));
    camera.CustomPlanes = new ClipPlanes(camera.Distance + 1, 100);
    Assert.Null(SceneStage.FindGround(camera, new Vector2(0.5f), ASPECT));
  }

  [Fact]
  public void OutsideTheBoardThereIsNoGround()
    => Assert.Null(SceneStage.FindGround(_camera, new Vector2(0.01f, 0.01f), ASPECT));

  [Fact]
  public void TheMarkerExistsOnlyOverABlock() {
    var marker = _scene.Model.GetMesh(ShapeModel.MARKER);
    _stage.Update(_camera, new Vector2(0.5f, 0.5f), ASPECT, 0.1f);
    Assert.NotNull(_stage.Hovered);
    Assert.Equal(1, Extract().GetInstances(marker).Length);
    _stage.Update(_camera, new Vector2(0.51f, 0.5f), ASPECT, 0.1f);
    Assert.Equal(1, Extract().GetInstances(marker).Length);
    _stage.Update(_camera, null, ASPECT, 0.1f);
    Assert.Null(_stage.Hovered);
    Assert.Equal(0, Extract().GetInstances(marker).Length);
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void SomeBlockIsMarkedWhereverThePointerIsOverThem(bool hasPerspective) {
    var camera = Create(hasPerspective);
    for (var index = 0; index < BlockField.SIDE * BlockField.SIDE; index++) {
      _stage.Update(camera, camera.Project(BlockField.GetPlace(index), ASPECT), ASPECT, 10);
      Assert.True(_stage.Hovered is not null, $"Nothing is marked over block {index}.");
    }
  }

  [Fact]
  public void AClickPaintsOnlyTheBlockUnderThePointer() {
    _stage.Update(_camera, new Vector2(0.5f, 0.5f), ASPECT, 0);
    var before = GetTints();
    _stage.Click();
    Assert.Single(before.Zip(GetTints()), pair => pair.First != pair.Second);
  }

  [Fact]
  public void AClickOutsideDoesNothing() {
    _stage.Update(_camera, Vector2.Zero, ASPECT, 0);
    var before = GetTints();
    _stage.Click();
    Assert.Equal(before, GetTints());
  }

  [Theory]
  [InlineData(Landmark.Tower, "Tower_Ring")]
  [InlineData(Landmark.Arch, "Arch_Ring")]
  public void TheRingTurnsInItsPlace(Landmark landmark, string name) {
    using var scene = new TestScene(landmark);
    var stage = new SceneStage(scene.World, scene.Model);
    var ring = scene.Model.GetMesh(name);
    var before = Extract(scene).GetInstances(ring)[0].World;
    stage.Update(_camera, null, ASPECT, 0.5f);
    var after = Extract(scene).GetInstances(ring)[0].World;
    Assert.NotEqual(before, after);
    Assert.Equal(before.Translation, after.Translation);
  }

  private static ICamera Create(bool hasPerspective)
    => hasPerspective ? new PerspectiveCamera() : new OrbitCamera();

  private Vector4[] GetTints()
    => [.. Extract().GetInstances(_scene.Model.GetMesh(ShapeModel.BLOCK)).ToArray().Select(block => block.Tint)];

  private RenderFrame Extract()
    => Extract(_scene);

  private static RenderFrame Extract(TestScene scene) {
    var frame = new RenderFrame();
    new RenderExtractor(scene.World).Extract(frame);
    return frame;
  }
}
