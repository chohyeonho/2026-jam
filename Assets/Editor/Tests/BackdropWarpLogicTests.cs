// 방 그림 배경을 일그러뜨리는 셈(BackdropWarpLogic)을 확인한다: 진행도에 따른 세기 곡선, 닿는 거리, 끄기.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class BackdropWarpLogicTests
{
    static readonly Vector2 Center = new Vector2(160f, 120f);
    const float Radius = 40f;

    static Vector4[] Rim()
    {
        var rim = new Vector4[BackdropWarpLogic.RimCount];
        for (int i = 0; i < rim.Length; i++) rim[i] = new Vector4(1f, 0f, 0f, 0f);
        return rim;
    }

    static BackdropPinch[] Pinches()
    {
        return new[]
        {
            new BackdropPinch { position = Center + new Vector2(Radius * 1.15f, 0f), direction = Vector2.right, strength = 14f, length = 9f, breadth = 16f },
            new BackdropPinch { position = Center + new Vector2(0f, Radius * 1.15f), direction = Vector2.right, strength = 9f, length = 12f, breadth = 20f },
        };
    }

    static Vector2 OffsetAt(Vector2 cell, float level)
    {
        return BackdropWarpLogic.Offset(cell, Center, Radius, level, 6f, 1.25f, 2.4f, 16f, Rim(), Pinches());
    }

    [Test]
    public void LevelIsZeroAtStartAndEnd()
    {
        Assert.AreEqual(0f, BackdropWarpLogic.LevelFor(0f));
        Assert.AreEqual(0f, BackdropWarpLogic.LevelFor(0.03f));
        Assert.AreEqual(0f, BackdropWarpLogic.LevelFor(0.97f));
        Assert.AreEqual(0f, BackdropWarpLogic.LevelFor(1f));
    }

    [Test]
    public void LevelPeaksAtHalf()
    {
        float peak = BackdropWarpLogic.LevelFor(0.5f);
        Assert.AreEqual(1f, peak, 0.0001f);
        for (int i = 0; i <= 100; i++)
            Assert.LessOrEqual(BackdropWarpLogic.LevelFor(i / 100f), peak, "progress " + i);
        Assert.Less(BackdropWarpLogic.LevelFor(0.4f), peak);
        Assert.Less(BackdropWarpLogic.LevelFor(0.6f), peak);
    }

    [Test]
    public void LevelIsFlatOnBothSides()
    {
        Assert.AreEqual(0.45f, BackdropWarpLogic.LevelFor(0.2f), 0.01f);
        Assert.AreEqual(0.45f, BackdropWarpLogic.LevelFor(0.8f), 0.01f);
    }

    [Test]
    public void OffIsZero()
    {
        Assert.AreEqual(0f, BackdropWarpLogic.LevelFor(false, 0.5f));
        Assert.AreEqual(1f, BackdropWarpLogic.LevelFor(true, 0.5f), 0.0001f);
        Assert.AreEqual(Vector2.zero, OffsetAt(Center + new Vector2(Radius * 1.3f, 0f), 0f));
    }

    [Test]
    public void OutsideReachIsNotMoved()
    {
        Assert.AreEqual(Vector2.zero, OffsetAt(Center + new Vector2(Radius * 2.5f, 0f), 1f));
        Assert.AreEqual(Vector2.zero, OffsetAt(Center + new Vector2(0f, -Radius * 3f), 1f));
    }

    [Test]
    public void FarPointMovesLessThanNearPoint()
    {
        // 집는 점과 잡음을 빼고 털 변위의 닿는 몫만 본다.
        float near = BackdropWarpLogic.Reach(Radius * 1.3f, Radius, 1.25f, 2.4f);
        float far = BackdropWarpLogic.Reach(Radius * 2.2f, Radius, 1.25f, 2.4f);
        Assert.Greater(near, far);
        Assert.Greater(far, 0f);
        Assert.AreEqual(1f, BackdropWarpLogic.Reach(Radius * 1.2f, Radius, 1.25f, 2.4f), 0.0001f);

        // 집는 점에서 먼 아래쪽에서, 공 가까운 자리가 먼 자리보다 많이 밀린다.
        float nearMove = OffsetAt(Center + new Vector2(0f, -Radius * 1.3f), 1f).magnitude;
        float farMove = OffsetAt(Center + new Vector2(0f, -Radius * 2.3f), 1f).magnitude;
        Assert.Greater(nearMove, farMove);
    }

    [Test]
    public void FollowMovesTowardTarget()
    {
        float shown = BackdropWarpLogic.Follow(0f, 1f, 0.1f);
        Assert.Greater(shown, 0f);
        Assert.Less(shown, 1f);
        Assert.AreEqual(1f, BackdropWarpLogic.Follow(0f, 1f, 10f), 0.001f);
    }
}
