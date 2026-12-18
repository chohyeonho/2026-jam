// 꼬리 당기기 셈(TailPullLogic, TailPullState)의 확인. 편집기 화면 없이 돈다.
// 부르는 줄: unity-test <worktree> EditMode TailPullLogicTests TestName
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class TailPullLogicTests
{
    // 꼬리는 화면에서 뿌리 (100, 100)에서 끝 (200, 100)으로 오른쪽으로 뻗어 있다. 잡히는 범위는 20픽셀, 끝까지 뽑는 거리는 100픽셀이다.
    static readonly Vector2 Root = new Vector2(100f, 100f);
    static readonly Vector2 Tip = new Vector2(200f, 100f);
    static readonly Vector2 BallCenter = new Vector2(40f, 100f);
    const float BallRadius = 60f;
    const float Reach = 20f;
    const float Full = 100f;

    static TailPullState Cleared()
    {
        return new TailPullState { Enabled = true };
    }

    static bool Begin(TailPullState state, Vector2 pointer, bool rootFacing = true)
    {
        return state.Begin(pointer, Root, Tip, Reach, rootFacing, BallCenter, BallRadius);
    }

    [Test]
    public void DragAlongTail_PullGrows()
    {
        TailPullState state = Cleared();
        Assert.IsTrue(Begin(state, new Vector2(150f, 105f)));
        state.Drag(new Vector2(170f, 105f), Full);
        float a = state.Pulled;
        state.Drag(new Vector2(200f, 105f), Full);
        float b = state.Pulled;
        Assert.AreEqual(0.2f, a, 1e-4f);
        Assert.AreEqual(0.5f, b, 1e-4f);
        Assert.Greater(b, a);
        Assert.Greater(TailPullLogic.Stretch(b, 1.4f), TailPullLogic.Stretch(a, 1.4f));
    }

    [Test]
    public void DragAcrossTail_PullStaysZero()
    {
        TailPullState state = Cleared();
        Assert.IsTrue(Begin(state, new Vector2(150f, 100f)));
        state.Drag(new Vector2(150f, 180f), Full);
        Assert.AreEqual(0f, state.Pulled, 1e-4f);
    }

    [Test]
    public void DragAgainstTail_PullIsZero()
    {
        TailPullState state = Cleared();
        Assert.IsTrue(Begin(state, new Vector2(150f, 100f)));
        state.Drag(new Vector2(60f, 100f), Full);
        Assert.AreEqual(0f, state.Pulled, 1e-4f);
        Assert.AreEqual(0f, TailPullLogic.Pulled(new Vector2(150f, 100f), new Vector2(60f, 100f), Vector2.right, Full), 1e-4f);
    }

    [Test]
    public void PastThreshold_PulledOutOnce()
    {
        TailPullState state = Cleared();
        Assert.IsTrue(Begin(state, new Vector2(150f, 100f)));
        Assert.IsFalse(state.Drag(new Vector2(240f, 100f), Full));
        Assert.IsFalse(state.IsOut);
        Assert.IsTrue(state.Drag(new Vector2(260f, 100f), Full));
        Assert.IsTrue(state.IsOut);
        // 더 끌어도, 다시 잡으려 해도 두 번 뽑히지 않는다.
        Assert.IsFalse(state.Drag(new Vector2(300f, 100f), Full));
        Assert.IsFalse(Begin(state, new Vector2(150f, 100f)));
        Assert.IsFalse(state.Drag(new Vector2(400f, 100f), Full));
        // 뽑힌 뒤에는 시간이 흘러도 되돌아가지 않는다.
        state.Tick(1f, 0.25f);
        Assert.AreEqual(1f, state.Pulled, 1e-4f);
        Assert.IsTrue(state.IsOut);
    }

    [Test]
    public void Release_ReturnsToZero()
    {
        TailPullState state = Cleared();
        Assert.IsTrue(Begin(state, new Vector2(150f, 100f)));
        state.Drag(new Vector2(200f, 100f), Full);
        Assert.AreEqual(0.5f, state.Pulled, 1e-4f);
        // 잡고 있는 동안에는 시간이 흘러도 그대로다.
        state.Tick(1f, 0.25f);
        Assert.AreEqual(0.5f, state.Pulled, 1e-4f);
        state.End();
        state.Tick(0.05f, 0.25f);
        Assert.AreEqual(0.3f, state.Pulled, 1e-4f);
        state.Tick(0.25f, 0.25f);
        Assert.AreEqual(0f, state.Pulled, 1e-4f);
        Assert.IsFalse(state.IsOut);
        Assert.AreEqual(1f, TailPullLogic.Stretch(state.Pulled, 1.4f), 1e-4f);
    }

    [Test]
    public void StartOutsideReach_NotGrabbed()
    {
        TailPullState state = Cleared();
        Assert.IsFalse(Begin(state, new Vector2(150f, 140f)));
        Assert.IsFalse(state.Grabbing);
        Assert.IsFalse(state.Drag(new Vector2(400f, 140f), Full));
        Assert.AreEqual(0f, state.Pulled, 1e-4f);
        // 꼬리 뿌리가 공 뒤쪽이면 공의 화면 원 안은 가려진 곳이라 잡히지 않는다. 원 밖으로 삐져나온 데는 잡힌다.
        Assert.IsFalse(Begin(state, new Vector2(98f, 100f), false));
        Assert.IsTrue(Begin(state, new Vector2(150f, 100f), false));
    }

    [Test]
    public void BeforeClear_Disabled()
    {
        var state = new TailPullState();
        Assert.IsFalse(state.Enabled);
        Assert.IsFalse(Begin(state, new Vector2(150f, 100f)));
        Assert.IsFalse(state.Drag(new Vector2(400f, 100f), Full));
        Assert.AreEqual(0f, state.Pulled, 1e-4f);
        Assert.IsFalse(state.IsOut);
    }
}
