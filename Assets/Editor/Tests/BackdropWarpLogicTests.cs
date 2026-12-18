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
    public void ReverseLevelIsFullAtStartAndZeroWhenDone()
    {
        Assert.AreEqual(1f, BackdropWarpLogic.ReverseLevel(0f));
        Assert.AreEqual(0.5f, BackdropWarpLogic.ReverseLevel(0.5f), 1e-6f);
        Assert.AreEqual(0f, BackdropWarpLogic.ReverseLevel(1f));
        Assert.AreEqual(1f, BackdropWarpLogic.ReverseLevel(-0.2f));
        Assert.AreEqual(0f, BackdropWarpLogic.ReverseLevel(1.3f));
        Assert.Greater(BackdropWarpLogic.ReverseLevel(0.2f), BackdropWarpLogic.ReverseLevel(0.6f));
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

        // 방 가장자리 몫을 주면 닿는 거리 밖에도 그 몫이 남는다.
        Assert.AreEqual(0.7f, BackdropWarpLogic.ReachFar(Radius * 4f, Radius, 1.25f, 2.4f, 0.7f), 0.0001f);
        Assert.AreEqual(1f, BackdropWarpLogic.ReachFar(Radius * 1.2f, Radius, 1.25f, 2.4f, 0.7f), 0.0001f);
    }

    [Test]
    public void StrengthIsGentlerThanLevelAtTheTop()
    {
        Assert.AreEqual(0f, BackdropWarpLogic.Strength(0f));
        Assert.AreEqual(1f, BackdropWarpLogic.Strength(1f), 0.0001f);
        // 꼭대기(1)가 평평한 단(0.45)의 2배를 넘지 않는다.
        Assert.Less(BackdropWarpLogic.Strength(1f) / BackdropWarpLogic.Strength(BackdropWarpLogic.FlatLevel), 2f);
        Assert.Greater(BackdropWarpLogic.Strength(1f), BackdropWarpLogic.Strength(BackdropWarpLogic.FlatLevel));
    }

    [Test]
    public void NoNetPullTowardTheBall()
    {
        // 화면 격자점들의 미는 벡터를 공 중심 쪽 성분으로 평균하면 0에 가깝다: 방이 공 쪽으로 오그라들지 않는다.
        // 털 방향이 모두 공 바깥을 향하는(예전 셈이면 가장 크게 오그라드는) 둘레로 본다. 잡음을 여러 자리로 옮겨 가며 평균한다.
        var rim = new Vector4[BackdropWarpLogic.RimCount];
        for (int i = 0; i < rim.Length; i++)
        {
            float angle = i * Mathf.PI * 2f / rim.Length;
            rim[i] = new Vector4(Mathf.Cos(angle), Mathf.Sin(angle), 0f, 0f);
        }
        var pinches = new[]
        {
            new BackdropPinch { position = Center + new Vector2(Radius * 1.15f, 0f), direction = Vector2.right, strength = 30f, length = 22f, breadth = 36f },
            new BackdropPinch { position = Center + new Vector2(0f, Radius * 1.15f), direction = Vector2.up, strength = 22f, length = 26f, breadth = 40f },
        };
        double towardBall = 0, size = 0, sumX = 0, sumY = 0;
        int count = 0;
        for (int s = 0; s < 16; s++)
        {
            var shape = new BackdropWarpShape { farShare = 0.7f, noiseShare = 0.5f, turnRadians = 50f * Mathf.Deg2Rad, shift = new Vector2(s * 13.7f, s * 29.3f) };
            for (float y = 4f; y < 240f; y += 8f)
                for (float x = 4f; x < 320f; x += 8f)
                {
                    var cell = new Vector2(x, y);
                    Vector2 toBall = Center - cell;
                    if (toBall.sqrMagnitude < 1f) continue;
                    Vector2 offset = BackdropWarpLogic.Offset(cell, Center, Radius, 1f, 16f, 1.15f, 2.6f, 16f, rim, pinches, shape);
                    towardBall += Vector2.Dot(offset, toBall.normalized);
                    sumX += offset.x;
                    sumY += offset.y;
                    size += offset.magnitude;
                    count++;
                }
        }
        double meanSize = size / count;
        Assert.Greater(meanSize, 2.0, "밀리기는 해야 한다");
        Assert.Less(System.Math.Abs(towardBall / count), 0.12 * meanSize, "공 쪽으로 모이는 알짜 끌림");
        Assert.Less(System.Math.Abs(sumX / count), 0.12 * meanSize, "가로로 치우친 알짜 밀림");
        Assert.Less(System.Math.Abs(sumY / count), 0.12 * meanSize, "세로로 치우친 알짜 밀림");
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
