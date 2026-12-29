// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Roxy.Entities;
using Sylphie.Engine;

namespace Prototype.Scene.Tests;

public sealed class SceneSystemsTests : IDisposable {
  private readonly TestScene _scene = new();

  public void Dispose()
    => _scene.Dispose();

  [Theory]
  [InlineData(0, BlockSystem.HEIGHT)]
  [InlineData(BlockSystem.REACH / 2, BlockSystem.HEIGHT / 2)]
  [InlineData(BlockSystem.REACH, 0)]
  [InlineData(BlockSystem.REACH + 1, 0)]
  public void ABlockRisesLessTheFartherThePointerIs(float distance, float expected) {
    var block = AddBlock();
    BlockSystem.Prepare(_scene.World).Run(default, new Touch(new Vector3(2 + distance, 0, 1), 10));
    var place = _scene.GetTransform(block).World.Translation;
    Assert.True(Vector3.Distance(new Vector3(2, expected, 1), place) < 1e-3f, $"It is at {place}.");
  }

  [Fact]
  public void ABlockGoesDownLittleByLittleWithoutAPointer() {
    var block = AddBlock();
    var system = BlockSystem.Prepare(_scene.World);
    system.Run(default, new Touch(new Vector3(2, 0, 1), 10));
    system.Run(default, new Touch(null, 0.05f));
    Assert.InRange(_scene.GetTransform(block).World.M42, 0.1f, BlockSystem.HEIGHT - 0.1f);
    system.Run(default, new Touch(null, 10));
    Assert.Equal(0, _scene.GetTransform(block).World.M42, 3);
  }

  [Fact]
  public void WhatSpinsStaysInItsPlace() {
    var entity = Add();
    _scene.World.Add(entity, new Spin { Rest = Matrix4x4.CreateTranslation(3, 2, 1), Speed = MathF.PI });
    SpinSystem.Prepare(_scene.World).Run(default, new Touch(null, 0.5f));
    var world = _scene.GetTransform(entity).World;
    Assert.Equal(new Vector3(3, 2, 1), world.Translation);
    Assert.True(Vector3.Distance(-Vector3.UnitZ, Vector3.TransformNormal(Vector3.UnitX, world)) < 1e-5f);
  }

  private Entity AddBlock() {
    var entity = Add();
    _scene.World.Add(entity, new Block { Place = new Vector3(2, 0, 1) });
    return entity;
  }

  private Entity Add() {
    var entity = _scene.World.Create();
    _scene.World.Add(entity, new Transform { World = Matrix4x4.Identity });
    return entity;
  }
}
