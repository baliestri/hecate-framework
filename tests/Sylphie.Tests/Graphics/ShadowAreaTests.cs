// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class ShadowAreaTests {
  private const uint SIZE = 4096;
  private const float WIDE = 16f / 9;
  private readonly static Vector3 _sun = Vector3.Normalize(new Vector3(0.35f, 0.85f, 0.4f));
  private readonly static Vector3 _lowSun = Vector3.Normalize(new Vector3(0.75f, 0.28f, 0.35f));
  private readonly static Bounds _scene = new(new Vector3(-2000, -0.2f, -2000), new Vector3(2000, 3.4f, 2000));

  public static MatrixTheoryData<float, float, float, float> Cameras
    => new([0, 12.3f, -700], [0, 0.1f, 0.3f, 0.6f], [-100, 0, 100], [WIDE, 21f / 9, 0.6f]);

  /// <summary>With room for the softness of the edges, which reads two texels to each side.</summary>
  [Theory]
  [MemberData(nameof(Cameras))]
  public void EverythingOnTheScreenIsInside(float target, float turning, float zoom, float aspect) {
    var camera = CreateCamera(new Vector3(target, 1, target * -0.4f), turning, zoom);
    foreach (var sun in new[] { _sun, _lowSun, Vector3.UnitY, -Vector3.UnitZ }) {
      var area = Create(camera, aspect, sun, _scene);
      const float LIMIT = 1 - 2 * 2.5f / SIZE;
      for (var x = 0; x <= 4; x++) {
        for (var y = 0; y <= 4; y++) {
          var ray = camera.GetRay(new Vector2(x / 4f, y / 4f), aspect);
          foreach (var height in new[] { _scene.Minimum.Y, 1, _scene.Maximum.Y }) {
            var place = Vector3.Transform(ray.HitPlane(height)!.Value, area.ViewProjection);
            Assert.InRange(place.X, -LIMIT, LIMIT);
            Assert.InRange(place.Y, -LIMIT, LIMIT);
            Assert.InRange(place.Z, 0, 1);
          }
        }
      }
    }
  }

  /// <summary>The texels stay in the same places of the world, so the edge of a still shadow is drawn the same.</summary>
  [Theory]
  [InlineData(0)]
  [InlineData(300)]
  public void MovingAndTurningTheCameraKeepsTheTexelsInPlace(float start) {
    var point = new Vector3(start + 1.234f, 0.5f, 2.345f);
    var first = Create(CreateCamera(new Vector3(start, 1, 0), 0, 0), WIDE, _sun, _scene);
    var expected = GetTexel(first, point);
    var hasMoved = false;
    for (var step = 1; step <= 60; step++) {
      var camera = CreateCamera(new Vector3(start + step * 0.0137f, 1, step * -0.0071f), step * 0.01f, 0);
      var area = Create(camera, WIDE, _sun, _scene);
      Assert.Equal(first.Texel, area.Texel);
      var offset = GetTexel(area, point) - expected;
      hasMoved |= offset.Length() > 1;
      Assert.InRange(Vector2.Distance(offset, Vector2.Round(offset)), 0, 0.03f);
    }

    Assert.True(hasMoved);
  }

  /// <summary>The tower is far to the side of the sun, and its top casts on the middle of the screen.</summary>
  [Fact]
  public void SomethingTallOutsideTheScreenCastsIntoIt() {
    var camera = CreateCamera(new Vector3(50, 0, 20), 0, 100);
    var top = camera.Target + _lowSun * 60;
    var screen = camera.Project(top, WIDE);
    Assert.False(screen.X is >= 0 and <= 1 && screen.Y is >= 0 and <= 1);
    var tower = new Bounds(top with { Y = 0 } - new Vector3(1, 0, 1), top + new Vector3(1, 0, 1));
    var area = Create(camera, WIDE, _lowSun,
      new Bounds(new Vector3(-100, 0, -100), new Vector3(100, 1, 100)).Union(tower));
    var caster = Vector3.Transform(top, area.ViewProjection);
    var ground = Vector3.Transform(camera.Target, area.ViewProjection);
    Assert.Equal(ground.X, caster.X, 4);
    Assert.Equal(ground.Y, caster.Y, 4);
    Assert.InRange(caster.Z, 0, ground.Z);
    Assert.Equal(60 / area.Depth, ground.Z - caster.Z, 4);
  }

  /// <summary>It is drawn only for its shadow, so what it costs the others is depth, and never their sharpness.</summary>
  [Theory]
  [InlineData(20)]
  [InlineData(300)]
  public void WhatOnlyCastsIsInsideWithoutChangingTheSize(float height) {
    var camera = CreateCamera(new Vector3(50, 0, 20), 0, 0);
    // A wide scene would already start the map above them.
    var scene = new Bounds(camera.Target - new Vector3(10, 0, 10), camera.Target + new Vector3(10, 3.4f, 10));
    var top = camera.Target + _lowSun * (height / _lowSun.Y);
    var casters = new Bounds(top - new Vector3(3, 1, 3), top + new Vector3(3, 1, 3));
    var alone = Create(camera, WIDE, _lowSun, scene);
    var area = ShadowArea.Create(camera.View, camera.GetProjection(WIDE), _lowSun, scene, casters, SIZE);
    Assert.Equal(alone.Texel, area.Texel);
    Assert.Equal(GetTexel(alone, camera.Target), GetTexel(area, camera.Target));
    // As part of the scene, it would make every shadow softer.
    Assert.True(Create(camera, WIDE, _lowSun, scene.Union(casters)).Texel > area.Texel * 1.2f);
    var caster = Vector3.Transform(top, area.ViewProjection);
    var ground = Vector3.Transform(camera.Target, area.ViewProjection);
    Assert.Equal(ground.X, caster.X, 3);
    Assert.Equal(ground.Y, caster.Y, 3);
    Assert.InRange(caster.Z, 0, ground.Z);
  }

  /// <summary>The first shadow map had 2048 texels over 20 meters.</summary>
  [Fact]
  public void IsAsSharpAsTheFirstMap() {
    var area = Create(CreateCamera(new Vector3(0, 1, 0), 0, 0), WIDE, _sun, _scene);
    Assert.InRange(area.Texel, 0.005f, 20f / 2048 * 1.01f);
    var across = Vector3.Normalize(Vector3.Cross(_sun, Vector3.UnitY));
    Assert.Equal(100, Vector2.Distance(GetTexel(area, Vector3.Zero), GetTexel(area, across * area.Texel * 100)), 1);
  }

  [Fact]
  public void FollowsTheZoom() {
    var near = Create(CreateCamera(Vector3.Zero, 0, 100), WIDE, _sun, _scene);
    var far = Create(CreateCamera(Vector3.Zero, 0, -100), WIDE, _sun, _scene);
    Assert.True(near.Texel < far.Texel * 0.6f);
  }

  [Fact]
  public void AcceptsAPerspective() {
    var view = Matrix4x4.CreateLookAt(new Vector3(5, 3, 8), new Vector3(5, 1, 0), Vector3.UnitY);
    var projection = Matrix4x4.CreatePerspectiveFieldOfView(1, WIDE, 0.1f, 50);
    var area = ShadowArea.Create(view, projection, _sun, _scene, Bounds.Empty, SIZE);
    Assert.InRange(area.Texel * SIZE, 50, 150);
    foreach (var point in new[] { new Vector3(5, 0, 0), new Vector3(5, 3, -30), new Vector3(20, 0, -35) }) {
      var clip = Vector4.Transform(new Vector4(point, 1), view * projection);
      Assert.InRange(MathF.Abs(clip.X / clip.W), 0, 1);
      var place = Vector3.Transform(point, area.ViewProjection);
      Assert.InRange(MathF.Max(MathF.Abs(place.X), MathF.Abs(place.Y)), 0, 1);
      Assert.InRange(place.Z, 0, 1);
    }
  }

  [Fact]
  public void AcceptsAFrameThatShowsNothing() {
    var camera = CreateCamera(Vector3.Zero, 0, 0);
    var above = new Bounds(new Vector3(-1, 500, -1), new Vector3(1, 501, 1));
    foreach (var scene in new[] { Bounds.Empty, above }) {
      var area = Create(camera, WIDE, _sun, scene);
      Assert.True(float.IsFinite(area.ViewProjection.GetDeterminant()));
      Assert.True(area.Texel > 0);
      Assert.True(area.Depth is > 0 and < 2000);
    }
  }

  private static ShadowArea Create(OrbitCamera camera, float aspect, Vector3 sun, in Bounds scene)
    => ShadowArea.Create(camera.View, camera.GetProjection(aspect), sun, scene, Bounds.Empty, SIZE);

  private static Vector2 GetTexel(in ShadowArea area, Vector3 point) {
    var place = Vector3.Transform(point, area.ViewProjection);
    return new Vector2(place.X, place.Y) * SIZE / 2;
  }

  private static OrbitCamera CreateCamera(Vector3 target, float turning, float zoom) {
    var camera = new OrbitCamera { Target = target };
    camera.Zoom(zoom);
    camera.Update(10);
    camera.Turn(1);
    camera.Update(turning);
    return camera;
  }
}
