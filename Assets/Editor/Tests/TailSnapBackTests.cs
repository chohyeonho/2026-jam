// 꼬리를 충분히 당기면 클리어되고, 꼬리는 뽑혀 나가지 않고 놓은 고무줄처럼 퉁 하고 제자리로 돌아가는지의 확인(TailPullLogic, TailPullState). 편집기 화면 없이 돈다.
// 부르는 줄: unity-test <worktree> EditMode TailSnapBackTests TestName
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class TailSnapBackTests
{
    // 꼬리는 화면에서 뿌리 (500, 500)에서 끝 (600, 500)으로 뻗어 있고, 가운데는 잡는 자리 (550, 500)이다. 잡히는 범위는 20픽셀, 충분히 당긴 것으로 치는 거리는 100픽셀이다.
    static readonly Vector2 Root = new Vector2(500f, 500f);
    static readonly Vector2 Tip = new Vector2(600f, 500f);
    static readonly Vector2 Grab = new Vector2(550f, 500f);
    const float Full = 100f;

    static TailPullState Grabbed()
    {
        var state = new TailPullState { Enabled = true };
        Assert.IsTrue(state.Begin(Grab, Root, Tip, 20f, true, new Vector2(440f, 500f), 60f));
        return state;
    }

    static void Settle(TailPullState state)
    {
        for (int i = 0; i < 40; i++) state.Tick(0.05f, 0.25f);
    }

    [Test]
    public void ReleasedShort_NotCleared_TailBackAtRest()
    {
        TailPullState state = Grabbed();
        Assert.IsFalse(state.Drag(new Vector2(640f, 500f), Full));
        Assert.AreEqual(0.9f, state.Pulled, 1e-4f);
        state.End();
        Assert.IsFalse(state.IsOut);
        Assert.IsTrue(state.Snapping);
        Settle(state);
        Assert.IsFalse(state.IsOut);
        Assert.IsFalse(state.Snapping);
        Assert.AreEqual(0f, state.Pulled, 1e-6f);
        Assert.AreEqual(0f, state.Follow, 1e-6f);
        // 다시 잡아 당길 수 있다.
        Assert.IsTrue(state.Begin(Grab, Root, Tip, 20f, true, new Vector2(440f, 500f), 60f));
    }

    [Test]
    public void PastDistance_ClearsOnce_TailStaysOnBody()
    {
        TailPullState state = Grabbed();
        Assert.IsFalse(state.Drag(new Vector2(649f, 500f), Full));
        Assert.IsTrue(state.Drag(new Vector2(651f, 500f), Full));
        Assert.IsTrue(state.IsOut);
        Assert.IsFalse(state.Grabbing);
        Assert.IsFalse(state.Drag(new Vector2(700f, 500f), Full));
        // 클리어된 순간부터 꼬리는 제자리로 돌아가기 시작하고, 끝나면 따라가는 몫이 0(쉬는 자리)이다.
        Assert.IsTrue(state.Snapping);
        Assert.AreEqual(1f, state.Follow, 1e-6f);
        Settle(state);
        Assert.IsFalse(state.Snapping);
        Assert.AreEqual(0f, state.Follow, 1e-6f);
        Assert.IsTrue(state.IsOut);
        // 꼬리 곡선의 첫 점은 언제나 뿌리다(몸에 붙어 있다). 끝점이 쉬는 자리를 지나친 때에도 그렇다.
        var root = new Vector3(0f, 0f, -1f);
        var rest = new Vector3(0f, 1f, -1f);
        var pulled = new Vector3(0f, 4f, -1f);
        var points = new Vector3[7];
        foreach (float follow in new[] { 1f, 0.4f, 0f, -0.25f })
        {
            TailPullLogic.Curve(root, Vector3.back, rest + (pulled - rest) * follow, points);
            Assert.AreEqual(0f, (points[0] - root).magnitude, 1e-6f);
        }
    }

    [Test]
    public void Snap_GoesBackFast_PassesRest_ShakesAndStops()
    {
        Assert.AreEqual(1f, TailPullLogic.SnapFollow(0f), 1e-4f);
        Assert.AreEqual(0f, TailPullLogic.SnapFollow(1f), 1e-3f);
        float lowest = 1f;
        int crossings = 0;
        float before = TailPullLogic.SnapFollow(0f);
        float firstCross = -1f;
        for (int i = 1; i <= 600; i++)
        {
            float t = i / 600f;
            float now = TailPullLogic.SnapFollow(t);
            lowest = Mathf.Min(lowest, now);
            if ((before > 0f) != (now > 0f) && Mathf.Abs(now - before) > 1e-6f)
            {
                crossings++;
                if (firstCross < 0f) firstCross = t;
            }
            before = now;
        }
        // 빠르게 돌아간다: 전체 길이의 4분의 1이 되기 전에 제자리에 닿는다.
        Assert.Less(firstCross, 0.25f);
        Assert.Greater(firstCross, 0f);
        // 제자리를 조금 지나친다(당긴 거리의 10%~40%).
        Assert.Less(lowest, -0.1f);
        Assert.Greater(lowest, -0.4f);
        // 두어 번 떤다(제자리를 두 번 넘게 지난다).
        Assert.GreaterOrEqual(crossings, 2);
        // 끝 무렵에는 거의 멎어 있다.
        Assert.Less(Mathf.Abs(TailPullLogic.SnapFollow(0.9f)), 0.02f);
    }

    [Test]
    public void WeakPull_SnapsWithSameCurve_Smaller()
    {
        // 덜 당기고 놓으면 같은 탄성으로 돌아가는데, 당긴 거리가 짧은 만큼 지나치는 거리도 짧다.
        TailPullState state = Grabbed();
        state.Drag(new Vector2(580f, 500f), Full);
        state.End();
        state.Tick(0.12f, 0.25f);
        Assert.AreEqual(TailPullLogic.SnapFollow(0.12f / TailPullLogic.SnapSeconds), state.Follow, 1e-5f);
        Assert.Less(state.Follow, 0f);
        // 밖(트윈)이 돌리는 동안에는 Tick이 따라가는 몫을 건드리지 않는다.
        TailPullState driven = Grabbed();
        driven.ExternalSnap = true;
        driven.End();
        driven.Tick(0.12f, 0.25f);
        Assert.AreEqual(1f, driven.Follow, 1e-6f);
        driven.SetFollow(-0.2f);
        Assert.AreEqual(-0.2f, driven.Follow, 1e-6f);
        driven.FinishSnap();
        Assert.AreEqual(0f, driven.Follow, 1e-6f);
    }

    [Test]
    public void ScreenEdge_IsNotPulledEnough_OnlyDistanceCounts()
    {
        // 포인터가 화면(1920x1080) 가장자리에 닿아도 따로 치지 않는다: 당긴 양은 꼬리 가운데 (550, 500)에서의 거리 그대로다.
        // 여기서는 끝까지 뽑는 거리를 1000픽셀로 두어, 가장자리까지 끌어도 그 거리에 못 미치게 한다.
        const float far = 1000f;
        Vector2[] atEdge = { new Vector2(560f, 1079f), new Vector2(560f, 1f), new Vector2(1f, 500f), new Vector2(560f, 1200f) };
        foreach (Vector2 p in atEdge)
        {
            TailPullState state = Grabbed();
            Assert.IsFalse(state.Drag(p, far), p.ToString());
            Assert.IsFalse(state.IsOut, p.ToString());
            Assert.AreEqual((p - Grab).magnitude / far, state.Pulled, 1e-4f, p.ToString());
            state.End();
            Settle(state);
            Assert.IsFalse(state.IsOut, p.ToString());
        }
    }

    [TestCase(0f, 1f)]
    [TestCase(0f, -1f)]
    [TestCase(-1f, 0f)]
    [TestCase(1f, 0f)]
    [TestCase(0.6f, 0.8f)]
    [TestCase(-0.8f, -0.6f)]
    public void AnyDirection_ShortIsNotClear_FarIsClear(float x, float y)
    {
        // 위, 아래, 왼, 오른, 대각선 어느 쪽으로 당기든 꼬리 가운데 (550, 500)에서의 거리로 센다(여기서는 잡은 자리가 가운데다).
        var direction = new Vector2(x, y);
        TailPullState state = Grabbed();
        Assert.IsFalse(state.Drag(Grab + direction * 90f, Full));
        Assert.AreEqual(0.9f, state.Pulled, 1e-4f);
        Assert.IsFalse(state.IsOut);
        Assert.IsTrue(state.Drag(Grab + direction * 101f, Full));
        Assert.IsTrue(state.IsOut);
    }

    [Test]
    public void Distance_IsOnePointEightTimesTheOldOne()
    {
        // 앞 값은 화면 높이의 0.25(1080에서 270픽셀), 새 값은 그 1.8배인 0.45(486픽셀)다.
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        try
        {
            Assert.AreEqual(0.25f * 1.8f, settings.tailPullDistance, 1e-5f);
        }
        finally
        {
            Object.DestroyImmediate(settings);
        }
    }
}
