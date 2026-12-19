// 꼬리를 충분히 당긴 뒤 놓기 전까지 그 자리에 멈추고, 놓는 순간에만 퉁 돌아가는지 보는 확인(TailPullState). 편집기 화면 없이 돈다.
// TailPullLayer는 state.Holding인 동안 꼬리 끝 자리를 다시 셈하지 않고(Drag가 SetTip 앞에서 돌아간다), state.End()가 true일 때 터짐, 끝내기, PulledOut을 잇는다.
// 부르는 줄: unity-test <worktree> EditMode TailHoldSnapTests TestName
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class TailHoldSnapTests
{
    // TailPullLogicTests와 같은 꼬리: 화면에서 뿌리 (100, 100), 끝 (200, 100), 가운데 (150, 100). 잡히는 범위 20픽셀, 끝까지 당기는 거리 100픽셀.
    static readonly Vector2 Root = new Vector2(100f, 100f);
    static readonly Vector2 Tip = new Vector2(200f, 100f);
    static readonly Vector2 BallCenter = new Vector2(40f, 100f);
    const float BallRadius = 60f;
    const float Reach = 20f;
    const float Full = 100f;

    static bool Grab(TailPullState state)
    {
        return state.Begin(new Vector2(150f, 100f), Root, Tip, Reach, true, BallCenter, BallRadius);
    }

    // 잡고 가운데에서 110픽셀(오른쪽)까지 끌어 조건에 닿은 상태.
    static TailPullState Held()
    {
        var state = new TailPullState { Enabled = true };
        Assert.IsTrue(Grab(state));
        Assert.IsFalse(state.Drag(new Vector2(230f, 100f), Full));
        Assert.IsFalse(state.Holding);
        Assert.IsTrue(state.Drag(new Vector2(260f, 100f), Full));
        return state;
    }

    [Test]
    public void TailHoldSnap_AfterThreshold_MovingMouseKeepsTail()
    {
        TailPullState state = Held();
        Assert.IsTrue(state.Holding);
        Assert.IsTrue(state.Grabbing);
        Assert.IsTrue(state.IsOut);
        Assert.AreEqual(1f, state.Pulled, 1e-6f);
        Assert.AreEqual(1f, state.Follow, 1e-6f);
        // 마우스를 가운데로, 뿌리 쪽으로, 위아래로, 화면 밖으로 옮겨도 멈춘 채다: 당긴 양, 따라가는 몫이 그대로이고 돌아가기도 시작하지 않는다.
        Vector2[] moves =
        {
            new Vector2(150f, 100f), new Vector2(60f, 100f), new Vector2(150f, 400f), new Vector2(150f, -300f),
            new Vector2(-500f, -500f), new Vector2(900f, 20f), new Vector2(255f, 104f),
        };
        foreach (Vector2 p in moves)
        {
            Assert.IsFalse(state.Drag(p, Full), p.ToString());
            Assert.IsFalse(state.DragPulled(0f), p.ToString());
            Assert.IsTrue(state.Holding, p.ToString());
            Assert.AreEqual(1f, state.Pulled, 1e-6f, p.ToString());
            Assert.AreEqual(1f, state.Follow, 1e-6f, p.ToString());
            Assert.IsFalse(state.Snapping, p.ToString());
        }
        // 놓지 않고 오래 기다려도 그대로다.
        for (int i = 0; i < 40; i++) state.Tick(0.05f, 0.25f);
        Assert.IsTrue(state.Holding);
        Assert.AreEqual(1f, state.Follow, 1e-6f);
        Assert.IsFalse(state.Snapping);
    }

    [Test]
    public void TailHoldSnap_ReleaseAfterThreshold_SnapsBack()
    {
        TailPullState state = Held();
        Assert.IsFalse(state.Snapping);
        // 놓는 순간에만 퉁 돌아가기 시작한다.
        Assert.IsTrue(state.End());
        Assert.IsFalse(state.Holding);
        Assert.IsFalse(state.Grabbing);
        Assert.IsTrue(state.Snapping);
        // 지금 있는 탄성 그대로: 제자리를 조금 지나쳤다가(따라가는 몫이 0 아래) 떨며 멎는다.
        float lowest = 1f;
        float clock = 0f;
        while (state.Snapping && clock < 2f)
        {
            state.Tick(0.01f, 0.25f);
            clock += 0.01f;
            lowest = Mathf.Min(lowest, state.Follow);
        }
        Assert.Less(lowest, 0f);
        Assert.IsFalse(state.Snapping);
        Assert.AreEqual(0f, state.Follow, 1e-6f);
        Assert.AreEqual(TailPullLogic.SnapSeconds, clock, 0.02f);
        // 클리어는 그대로이고, 다시 잡히지 않는다.
        Assert.IsTrue(state.IsOut);
        Assert.IsFalse(Grab(state));
    }

    [Test]
    public void TailHoldSnap_ReleaseBeforeThreshold_JustReturns()
    {
        var state = new TailPullState { Enabled = true };
        Assert.IsTrue(Grab(state));
        Assert.IsFalse(state.Drag(new Vector2(220f, 100f), Full));
        Assert.AreEqual(0.7f, state.Pulled, 1e-4f);
        Assert.IsFalse(state.Holding);
        // 조건 전에 놓으면 클리어 없이(End가 false) 지금처럼 돌아간다.
        Assert.IsFalse(state.End());
        Assert.IsTrue(state.Snapping);
        for (int i = 0; i < 40; i++) state.Tick(0.05f, 0.25f);
        Assert.IsFalse(state.Snapping);
        Assert.AreEqual(0f, state.Follow, 1e-6f);
        Assert.AreEqual(0f, state.Pulled, 1e-4f);
        Assert.IsFalse(state.IsOut);
        // 다시 잡을 수 있다.
        Assert.IsTrue(Grab(state));
    }

    [Test]
    public void TailHoldSnap_FollowUpComesOnlyOnRelease_AfterSnapStarts()
    {
        // 이어지는 일(터짐, 끝내기, PulledOut)은 TailPullLayer가 state.End()의 true를 받아 한다. 조건에 닿은 때에는 그 신호가 없고, 놓는 때 한 번만 온다.
        TailPullState state = Held();
        bool followUp = false;
        state.Drag(new Vector2(400f, 100f), Full);
        state.Tick(0.5f, 0.25f);
        Assert.IsFalse(followUp);
        Assert.IsFalse(state.Snapping);
        if (state.End()) followUp = true;
        Assert.IsTrue(followUp);
        // 그 신호가 올 때 꼬리는 이미 돌아가기 시작했다.
        Assert.IsTrue(state.Snapping);
        // 두 번 놓아도 다시 오지 않는다.
        Assert.IsFalse(state.End());
        // 꼬리를 잡지 않은 채 놓은 것도 신호가 아니다.
        var idle = new TailPullState { Enabled = true };
        Assert.IsFalse(idle.End());
    }
}
