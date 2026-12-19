// 꼬리 당기기 셈(TailPullLogic, TailPullState)의 확인. 편집기 화면 없이 돈다.
// 부르는 줄: unity-test <worktree> EditMode TailPullLogicTests TestName
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class TailPullLogicTests
{
    // 꼬리는 화면에서 뿌리 (100, 100)에서 끝 (200, 100)으로 오른쪽으로 뻗어 있다. 꼬리 가운데는 (150, 100)이다. 잡히는 범위는 20픽셀, 끝까지 뽑는 거리는 100픽셀이다.
    static readonly Vector2 Root = new Vector2(100f, 100f);
    static readonly Vector2 Tip = new Vector2(200f, 100f);
    static readonly Vector2 Center = new Vector2(150f, 100f);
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

    // 카메라는 (0, 0, -10)에서 +z를 본다. 꼬리 뿌리는 공(원점, 반지름 1)의 카메라 쪽 겉 (0, 0, -1)이다. 포인터가 화면에서 x, y만큼 치우친 광선을 쏜다.
    static bool TipFor(float x, float y, out Vector3 tip)
    {
        var eye = new Vector3(0f, 0f, -10f);
        var root = new Vector3(0f, 0f, -1f);
        return TailPullLogic.TipOnPlane(eye, new Vector3(x, y, 9f) - Vector3.zero, root, Vector3.forward, Vector3.zero, 1f, 0.05f, out tip);
    }

    [Test]
    public void PointerLeft_TipIsLeft()
    {
        var root = new Vector3(0f, 0f, -1f);
        Assert.IsTrue(TipFor(-3f, 0f, out Vector3 left));
        Assert.Less(left.x, root.x - 1f);
        Assert.AreEqual(root.y, left.y, 1e-4f);
        Assert.IsTrue(TipFor(3f, 0f, out Vector3 right));
        Assert.Greater(right.x, root.x + 1f);
        Assert.IsTrue(TipFor(0f, 3f, out Vector3 up));
        Assert.Greater(up.y, root.y + 1f);
        Assert.AreEqual(root.x, up.x, 1e-4f);
        // 끝점은 뿌리를 지나고 카메라를 바라보는 평면 위에 있고, 광선 위에 있다(화면에서 포인터 자리다).
        Assert.AreEqual(root.z, left.z, 1e-4f);
        Assert.AreEqual(-3f, left.x, 1e-4f);
    }

    [Test]
    public void PointerOnRoot_TipIsRoot_AndParallelRayFails()
    {
        Assert.IsTrue(TipFor(0f, 0f, out Vector3 tip));
        // 공 겉에 닿는 광선이라 겉보다 조금 앞으로 당겨지지만 같은 광선 위다.
        Assert.AreEqual(0f, tip.x, 1e-4f);
        Assert.AreEqual(0f, tip.y, 1e-4f);
        Assert.LessOrEqual(tip.z, -1f);
        Assert.IsFalse(TailPullLogic.TipOnPlane(new Vector3(0f, 0f, -10f), Vector3.right, new Vector3(0f, 0f, -1f), Vector3.forward, Vector3.zero, 1f, 0.05f, out Vector3 _));
    }

    [Test]
    public void TipBehindBall_ComesInFrontOfBall()
    {
        // 뿌리가 공의 옆(실루엣)에 있으면 평면이 공 가운데를 지난다. 포인터가 공 위면 끝점은 공 속이 아니라 공 겉 앞이다.
        var eye = new Vector3(0f, 0f, -10f);
        var root = new Vector3(1f, 0f, 0f);
        Assert.IsTrue(TailPullLogic.TipOnPlane(eye, Vector3.forward, root, Vector3.forward, Vector3.zero, 1f, 0.05f, out Vector3 tip));
        Assert.AreEqual(-1.05f, tip.z, 1e-4f);
        Assert.AreEqual(0f, tip.x, 1e-4f);
    }

    [Test]
    public void Curve_StartsAtRootAlongNormal_EndsAtTip()
    {
        var root = new Vector3(0f, 0f, -1f);
        var tip = new Vector3(-3f, 0f, -1f);
        var points = new Vector3[9];
        TailPullLogic.Curve(root, Vector3.back, tip, points);
        Assert.AreEqual(0f, (points[0] - root).magnitude, 1e-5f);
        Assert.AreEqual(0f, (points[8] - tip).magnitude, 1e-5f);
        // 뿌리 가까이는 법선(-z) 쪽으로 나온다.
        Assert.Less(points[1].z, root.z);
        // 끝으로 갈수록 왼쪽으로 간다.
        for (int i = 1; i < points.Length; i++) Assert.Less(points[i].x, points[i - 1].x);
    }

    [Test]
    public void PullIsDistanceFromTailCenter()
    {
        // 당긴 양은 꼬리 가운데 (150, 100)에서 포인터까지의 거리 / 100이다.
        TailPullState state = Cleared();
        Assert.IsTrue(Begin(state, new Vector2(150f, 100f)));
        Assert.AreEqual(0f, state.Pulled, 1e-4f);
        state.Drag(new Vector2(170f, 100f), Full);
        Assert.AreEqual(0.2f, state.Pulled, 1e-4f);
        state.Drag(new Vector2(200f, 100f), Full);
        Assert.AreEqual(0.5f, state.Pulled, 1e-4f);
        // 뿌리 쪽으로 끌어도 가운데에서 멀어진 만큼 센다.
        state.Drag(new Vector2(110f, 100f), Full);
        Assert.AreEqual(0.4f, state.Pulled, 1e-4f);
        // 가운데로 돌아오면 0이다.
        state.Drag(Center, Full);
        Assert.AreEqual(0f, state.Pulled, 1e-4f);
    }

    [Test]
    public void SameDistanceFromCenter_SamePull_AnyDirection_AnyGrab()
    {
        // 가운데에서 60픽셀: 오른쪽, 왼쪽, 위, 아래, 대각선 어디든 0.6이다. 꼬리 가운데, 뿌리 가까이, 끝 가까이 어디를 잡았든 같다.
        const float d = 60f;
        float diag = d / Mathf.Sqrt(2f);
        Vector2[] around =
        {
            Center + new Vector2(d, 0f), Center + new Vector2(-d, 0f), Center + new Vector2(0f, d), Center + new Vector2(0f, -d),
            Center + new Vector2(diag, diag), Center + new Vector2(-diag, -diag), Center + new Vector2(diag, -diag),
        };
        Vector2[] grabs = { new Vector2(150f, 100f), new Vector2(105f, 100f), new Vector2(195f, 100f), new Vector2(170f, 110f) };
        foreach (Vector2 grab in grabs)
        foreach (Vector2 p in around)
        {
            TailPullState state = Cleared();
            Assert.IsTrue(Begin(state, grab), grab.ToString());
            Assert.IsFalse(state.Drag(p, Full), grab + " " + p);
            Assert.AreEqual(0.6f, state.Pulled, 1e-4f, grab + " " + p);
        }
        // 드래그 평면 위(월드)에서도 같다: 가운데 (0, 0.5, -1)에서 2만큼이면 어느 쪽이든 2 / 4 = 0.5다.
        var center = new Vector3(0f, 0.5f, -1f);
        Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, new Vector3(1f, 1f, 0f).normalized, new Vector3(-1f, 1f, 0f).normalized };
        foreach (Vector3 dir in dirs)
            Assert.AreEqual(0.5f, TailPullLogic.PulledFromCenter(center, center + dir * 2f, 4f), 1e-5f, dir.ToString());
        Assert.AreEqual(0f, TailPullLogic.PulledFromCenter(center, center, 4f), 1e-6f);
        Assert.AreEqual(1f, TailPullLogic.PulledFromCenter(center, center + Vector3.left * 5f, 4f), 1e-6f);
        Assert.AreEqual(0f, TailPullLogic.PulledFromCenter(center, center + Vector3.left * 5f, 0f), 1e-6f);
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
        // 충분히 당긴 뒤(클리어)에는 놓기 전까지 그 자리에 멈춰 있다. 놓으면 뽑혀 나가지 않고 퉁 하고 제자리로 돌아간다: 당긴 양은 그대로 1이고, 따라가는 몫은 0이 된다.
        Assert.IsTrue(state.Holding);
        Assert.IsFalse(state.Snapping);
        Assert.IsTrue(state.End());
        Assert.IsTrue(state.Snapping);
        state.Tick(1f, 0.25f);
        Assert.AreEqual(1f, state.Pulled, 1e-4f);
        Assert.AreEqual(0f, state.Follow, 1e-6f);
        Assert.IsFalse(state.Snapping);
        Assert.IsTrue(state.IsOut);
    }

    [Test]
    public void PastThreshold_AnyDirection_Clears()
    {
        // 뿌리 쪽(왼쪽)으로든 위로든 가운데에서 100픽셀을 넘으면 클리어다.
        TailPullState left = Cleared();
        Assert.IsTrue(Begin(left, new Vector2(150f, 100f)));
        Assert.IsFalse(left.Drag(new Vector2(60f, 100f), Full));
        Assert.IsTrue(left.Drag(new Vector2(40f, 100f), Full));
        TailPullState up = Cleared();
        Assert.IsTrue(Begin(up, new Vector2(190f, 100f)));
        Assert.IsFalse(up.Drag(new Vector2(150f, 190f), Full));
        Assert.IsTrue(up.Drag(new Vector2(150f, 210f), Full));
    }

    [Test]
    public void Release_ReturnsToZero()
    {
        TailPullState state = Cleared();
        Assert.AreEqual(0f, state.Follow, 1e-4f);
        Assert.IsTrue(Begin(state, new Vector2(150f, 100f)));
        Assert.AreEqual(1f, state.Follow, 1e-4f);
        state.Drag(new Vector2(200f, 100f), Full);
        Assert.AreEqual(0.5f, state.Pulled, 1e-4f);
        // 잡고 있는 동안에는 시간이 흘러도 그대로다.
        state.Tick(1f, 0.25f);
        Assert.AreEqual(0.5f, state.Pulled, 1e-4f);
        Assert.AreEqual(1f, state.Follow, 1e-4f);
        state.End();
        state.Tick(0.05f, 0.25f);
        Assert.AreEqual(0.3f, state.Pulled, 1e-4f);
        // 따라가는 몫은 부드럽게(SmoothDamp, 0.12초쯤) 줄어든다: 곧바로 0이 되지 않고, 조금 뒤에는 0이다.
        Assert.Less(state.Follow, 1f);
        Assert.IsTrue(state.Snapping);
        float before = state.Follow;
        state.Tick(0.05f, 0.25f);
        Assert.AreNotEqual(before, state.Follow);
        for (int i = 0; i < 20; i++) state.Tick(0.05f, 0.25f);
        Assert.AreEqual(0f, state.Pulled, 1e-4f);
        Assert.AreEqual(0f, state.Follow, 1e-6f);
        Assert.IsFalse(state.IsOut);
    }

    [Test]
    public void RayOnPlane_MeetsPlane_IgnoresBall()
    {
        // 누른 순간 만든 평면(뿌리 (0, 0, -1)을 지나고 카메라 화면과 평행)과 마우스 광선이 만나는 점.
        var eye = new Vector3(0f, 0f, -10f);
        var root = new Vector3(0f, 0f, -1f);
        Assert.IsTrue(TailPullLogic.RayOnPlane(eye, new Vector3(0f, 1f, 9f), root, Vector3.forward, out Vector3 grab));
        Assert.AreEqual(0f, (grab - new Vector3(0f, 1f, -1f)).magnitude, 1e-4f);
        // 포인터가 공 위에 있어도 재는 점은 평면 위다(공 겉으로 당기지 않는다).
        Assert.IsTrue(TailPullLogic.RayOnPlane(eye, new Vector3(-2f, 1f, 9f), root, Vector3.forward, out Vector3 left));
        Assert.AreEqual(-1f, left.z, 1e-4f);
        // 평면과 나란한 광선은 만나지 않는다(부르는 쪽이 마지막 값을 쥔다).
        Assert.IsFalse(TailPullLogic.RayOnPlane(eye, Vector3.up, root, Vector3.forward, out Vector3 _));
    }

    [Test]
    public void DragPulled_PopsOnceAtOne()
    {
        TailPullState state = Cleared();
        Assert.IsFalse(state.DragPulled(1f));
        Assert.IsTrue(Begin(state, new Vector2(150f, 100f)));
        Assert.IsFalse(state.DragPulled(0.6f));
        Assert.AreEqual(0.6f, state.Pulled, 1e-6f);
        Assert.IsTrue(state.DragPulled(1.2f));
        Assert.IsTrue(state.IsOut);
        Assert.IsFalse(state.DragPulled(1f));
    }

    [Test]
    public void StartOutsideReach_NotGrabbed()
    {
        TailPullState state = Cleared();
        Assert.IsFalse(Begin(state, new Vector2(150f, 140f)));
        Assert.IsFalse(state.Grabbing);
        Assert.IsFalse(state.Drag(new Vector2(400f, 140f), Full));
        Assert.AreEqual(0f, state.Pulled, 1e-4f);
        Assert.AreEqual(0f, state.Follow, 1e-4f);
        // 꼬리 뿌리가 공 뒤쪽이면 공의 화면 원 안은 가려진 곳이라 잡히지 않는다. 원 밖으로 삐져나온 데는 잡힌다.
        Assert.IsFalse(Begin(state, new Vector2(98f, 100f), false));
        Assert.IsTrue(Begin(state, new Vector2(150f, 100f), false));
    }

    [Test]
    public void ScreenEdge_AloneDoesNotClear()
    {
        // 화면 1920x1080, 끝까지 뽑는 거리는 화면 높이의 0.45(486픽셀). 꼬리가 화면 왼쪽 아래 구석 가까이 있다: 뿌리 (40, 70), 끝 (100, 70), 가운데 (70, 70).
        // 포인터가 화면 가장자리에 닿거나 화면 밖으로 나가도, 가운데에서 486픽셀이 안 되면 클리어되지 않는다.
        const float full = 0.45f * 1080f;
        var root = new Vector2(40f, 70f);
        var tip = new Vector2(100f, 70f);
        Vector2[] atEdge = { new Vector2(0f, 70f), new Vector2(70f, 0f), new Vector2(0f, 0f), new Vector2(-40f, 70f), new Vector2(70f, -40f), new Vector2(2f, 300f) };
        foreach (Vector2 p in atEdge)
        {
            var state = new TailPullState { Enabled = true };
            Assert.IsTrue(state.Begin(new Vector2(90f, 70f), root, tip, 20f, true, new Vector2(-200f, 70f), 60f));
            Assert.IsFalse(state.Drag(p, full), p.ToString());
            Assert.IsFalse(state.IsOut, p.ToString());
            Assert.Less(state.Pulled, 1f, p.ToString());
            Assert.AreEqual(TailPullLogic.PulledFromCenter(new Vector2(70f, 70f), p, full), state.Pulled, 1e-5f, p.ToString());
        }
        // 가장자리 띠를 당김으로 치던 셈과 그 설정 칸은 없다.
        Assert.IsNull(typeof(TailPullLogic).GetMethod("InEdgeBand"));
        Assert.IsNull(typeof(TailPullLogic).GetMethod("AtEdgePullingAway"));
        Assert.IsNull(typeof(TailPullLogic).GetMethod("PulledWithEdge"));
        Assert.IsNull(typeof(HairyBallSettings).GetField("tailPullEdgeShare"));
    }

    [Test]
    public void BeforeClear_Disabled()
    {
        var state = new TailPullState();
        Assert.IsFalse(state.Enabled);
        Assert.IsFalse(Begin(state, new Vector2(150f, 100f)));
        Assert.IsFalse(state.Grabbing);
        Assert.AreEqual(0f, state.Follow, 1e-4f);
    }
}
