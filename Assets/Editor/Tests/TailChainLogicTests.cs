// 꼬리 사슬 셈(TailChainLogic: 길이가 고정된 스프링 댐퍼 마디 사슬)과 사슬을 따라 놓는 꼬리 메시(BallCatLogic.WriteTailAlong)를 확인한다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class TailChainLogicTests
{
    const int Nodes = 7;
    const float Radius = 1f;
    const float SegmentLength = 0.9f / Nodes;
    const float Frame = 1f / 60f;

    static readonly Vector3 TailLocal = Vector3.back;

    static BallCatLook Look => BallCatLook.Default;
    static TailChainTuning Tuning => TailChainTuning.Default;

    // 원점에 놓인 반지름 1의 공과 그 꼬리 사슬. 공을 돌리면(rotation) 뿌리와 쉬는 방향이 같이 돈다.
    class Rig
    {
        public Quaternion rotation = Quaternion.identity;
        public float radius = Radius;
        public readonly Vector3[] restLocal = new Vector3[Nodes];
        public readonly Vector3[] restWorld = new Vector3[Nodes];
        public readonly Vector3[] positions = new Vector3[Nodes + 1];
        public readonly TailChainState state = new TailChainState(Nodes);

        public Rig()
        {
            var points = new Vector3[Nodes + 1];
            BallCatLogic.TailRestPoints(BallCatLook.Default, TailLocal, 1f, points);
            TailChainLogic.RestDirections(points, restLocal);
            Refresh();
            TailChainLogic.Reset(state, Normal, restWorld);
            Assemble();
        }

        public Vector3 Normal => rotation * TailLocal;
        public Vector3 Root => Normal * Radius;

        public void Refresh()
        {
            for (int i = 0; i < Nodes; i++) restWorld[i] = rotation * restLocal[i];
        }

        public void Assemble() => TailChainLogic.Assemble(state, Root, SegmentLength, positions);

        public int Step(float deltaSeconds)
        {
            Refresh();
            int steps = TailChainLogic.Step(state, Normal, restWorld, Root, SegmentLength, Vector3.zero, radius, Tuning, deltaSeconds);
            Assemble();
            return steps;
        }

        public float AngleFromRest()
        {
            Refresh();
            return TailChainLogic.MaxAngleFromRest(state, Normal, restWorld);
        }

        // 지금 공 자세에서 쉬는 꼴의 끝 자리.
        public Vector3 RestTip()
        {
            Refresh();
            var pose = new Vector3[Nodes];
            TailChainLogic.RestPose(Normal, restWorld, pose);
            Vector3 p = Root;
            for (int i = 0; i < Nodes; i++) p += pose[i] * SegmentLength;
            return p;
        }
    }

    // 공이 프레임마다 크게 돌고 프레임 길이도 들쭉날쭉하다.
    static Quaternion WildRotation(int i) => Quaternion.Euler(40f * Mathf.Sin(i * 0.9f), i * 37f, 25f * Mathf.Cos(i * 0.5f));
    static float WildDelta(int i) => i % 7 == 0 ? 0.2f : (i % 3 == 0 ? 1f / 30f : Frame);

    static bool Finite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);

    [Test]
    public void Defaults_AreTheStartValues()
    {
        TailChainTuning tuning = Tuning;
        Assert.AreEqual(7, tuning.nodes);
        Assert.AreEqual(6.5f, tuning.rootHz, 1e-4f);
        Assert.AreEqual(3.5f, tuning.tipHz, 1e-4f);
        Assert.AreEqual(0.75f, tuning.rootDamping, 1e-4f);
        Assert.AreEqual(0.55f, tuning.tipDamping, 1e-4f);
        Assert.AreEqual(18f, tuning.rootLimitDegrees, 1e-4f);
        Assert.AreEqual(32f, tuning.tipLimitDegrees, 1e-4f);
        Assert.AreEqual(1f / 120f, tuning.stepSeconds, 1e-6f);
        Assert.AreEqual(8, tuning.maxSteps);
        Assert.AreEqual(18f, TailChainLogic.LimitDegrees(tuning, 1, Nodes), 1e-3f);
        Assert.AreEqual(32f, TailChainLogic.LimitDegrees(tuning, Nodes - 1, Nodes), 1e-3f);

        // 설정 에셋의 기본값이 같은 값이다.
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        TailChainTuning fromAsset = TailChainTuning.From(settings);
        Object.DestroyImmediate(settings);
        Assert.AreEqual(tuning.nodes, fromAsset.nodes);
        Assert.AreEqual(tuning.rootHz, fromAsset.rootHz, 1e-4f);
        Assert.AreEqual(tuning.tipHz, fromAsset.tipHz, 1e-4f);
        Assert.AreEqual(tuning.rootDamping, fromAsset.rootDamping, 1e-4f);
        Assert.AreEqual(tuning.tipDamping, fromAsset.tipDamping, 1e-4f);
        Assert.AreEqual(tuning.rootLimitDegrees, fromAsset.rootLimitDegrees, 1e-4f);
        Assert.AreEqual(tuning.tipLimitDegrees, fromAsset.tipLimitDegrees, 1e-4f);
        Assert.AreEqual(tuning.stepSeconds, fromAsset.stepSeconds, 1e-6f);
        Assert.AreEqual(tuning.maxSteps, fromAsset.maxSteps);
        // 꼬리 길이는 공 반지름의 0.85~0.9배다.
        Assert.GreaterOrEqual(Look.tailLength, 0.85f);
        Assert.LessOrEqual(Look.tailLength, 0.9f);
    }

    [Test]
    public void Chain_AtRest_StaysAtRest_AndSleeps()
    {
        var rig = new Rig();
        for (int i = 0; i < 120; i++) rig.Step(Frame);
        Assert.Less(rig.AngleFromRest(), 1e-2f);
        Assert.IsTrue(rig.state.asleep);
    }

    [Test]
    public void SegmentLengths_AreAlwaysKept()
    {
        var rig = new Rig();
        for (int i = 0; i < 120; i++)
        {
            rig.rotation = WildRotation(i);
            rig.Step(WildDelta(i));
            Assert.AreEqual(0f, (rig.positions[0] - rig.Root).magnitude, 1e-5f, "root");
            for (int k = 1; k <= Nodes; k++)
                Assert.AreEqual(SegmentLength, (rig.positions[k] - rig.positions[k - 1]).magnitude, 1e-4f, "segment " + k);
        }
    }

    [Test]
    public void FirstSegment_StaysOnTheSurfaceNormal()
    {
        var rig = new Rig();
        for (int i = 0; i < 120; i++)
        {
            rig.rotation = WildRotation(i);
            rig.Step(WildDelta(i));
            Assert.Less((rig.state.directions[0] - rig.Normal).magnitude, 1e-5f, "direction " + i);
            Assert.Less((rig.positions[1] - (rig.Root + rig.Normal * SegmentLength)).magnitude, 1e-5f, "position " + i);
            Assert.AreEqual(0f, rig.state.angularVelocities[0].magnitude, 1e-6f);
        }
    }

    [Test]
    public void NeighbourAngles_StayWithinLimits()
    {
        // 공 파고듦 막기는 각도 제한보다 앞서니, 여기서는 공을 보지 않게(반지름 0) 하고 각도 제한만 본다.
        var rig = new Rig { radius = 0f };
        for (int i = 0; i < 120; i++)
        {
            rig.rotation = WildRotation(i);
            rig.Step(WildDelta(i));
            for (int k = 1; k < Nodes; k++)
            {
                float angle = Vector3.Angle(rig.state.directions[k - 1], rig.state.directions[k]);
                Assert.LessOrEqual(angle, TailChainLogic.LimitDegrees(Tuning, k, Nodes) + 0.05f, "frame " + i + " node " + k);
            }
        }
    }

    [Test]
    public void Tip_OvershootsOnce_ThenSettlesAndSleeps()
    {
        // 공을 한 번에 40도 돌리고 멈춘다: 끝이 0.5초 안에 쉬는 꼴을 한 번 넘어갔다가, 1초 안에 가라앉아 잔다.
        var rig = new Rig();
        rig.rotation = Quaternion.AngleAxis(40f, Vector3.up);
        Vector3 restTip = rig.RestTip();
        rig.Assemble();
        Vector3 start = rig.positions[Nodes] - restTip; // 처음 벗어난 쪽
        Assert.Greater(start.magnitude, 0.2f);
        float farthestPast = 0f;
        for (int i = 0; i < 60; i++)
        {
            rig.Step(Frame);
            float side = Vector3.Dot(rig.positions[Nodes] - restTip, start) / start.sqrMagnitude; // 처음 쪽이 +, 넘어가면 -
            if (i < 30) farthestPast = Mathf.Min(farthestPast, side);
        }
        Assert.Less(farthestPast, -0.001f, "overshoot");
        Assert.Greater(farthestPast, -0.6f, "not floppy");
        Assert.IsTrue(rig.state.asleep, "asleep after 1s");
        Assert.Less(rig.AngleFromRest(), 0.2f);
        for (int k = 0; k < Nodes; k++) Assert.AreEqual(0f, rig.state.angularVelocities[k].magnitude, 1e-6f, "velocity " + k);
    }

    [Test]
    public void NoNode_EntersTheBall()
    {
        var rig = new Rig();
        for (int i = 0; i < 120; i++)
        {
            rig.rotation = WildRotation(i);
            rig.Step(WildDelta(i));
            for (int k = 1; k <= Nodes; k++)
                Assert.GreaterOrEqual(rig.positions[k].magnitude, Radius - 1e-4f, "frame " + i + " node " + k);
        }
        // 방향을 억지로 공 안쪽으로 돌려 놓아도, 다음 셈에서 밖으로 나온다(시간이 흐르지 않아도).
        for (int k = 1; k < Nodes; k++) rig.state.directions[k] = Quaternion.AngleAxis(150f, Vector3.up) * rig.Normal;
        rig.Step(0f);
        for (int k = 1; k <= Nodes; k++)
            Assert.GreaterOrEqual(rig.positions[k].magnitude, Radius - 1e-4f, "forced node " + k);
        for (int i = 0; i < 30; i++)
        {
            rig.Step(Frame);
            for (int k = 1; k <= Nodes; k++)
                Assert.GreaterOrEqual(rig.positions[k].magnitude, Radius - 1e-4f, "after forced, frame " + i + " node " + k);
        }
    }

    [Test]
    public void GrowingFromZero_StartsAtRestPose_WithZeroVelocity()
    {
        // 새 상태(길이 0에서 막 자라기 시작)는 첫 셈에서 쉬는 꼴과 각속도 0으로 초기화된다.
        var rig = new Rig();
        rig.rotation = Quaternion.Euler(20f, 70f, -10f);
        rig.Refresh();
        var fresh = new TailChainState(Nodes);
        Assert.IsFalse(fresh.ready);
        int steps = TailChainLogic.Step(fresh, rig.Normal, rig.restWorld, rig.Root, 1e-4f, Vector3.zero, Radius, Tuning, Frame);
        Assert.AreEqual(0, steps);
        Assert.IsTrue(fresh.ready);
        Assert.IsTrue(fresh.asleep);
        Assert.Less(TailChainLogic.MaxAngleFromRest(fresh, rig.Normal, rig.restWorld), 1e-2f);
        for (int k = 0; k < Nodes; k++) Assert.AreEqual(0f, fresh.angularVelocities[k].magnitude, 0f, "velocity " + k);

        // 흔들리던 사슬도 Reset하면 같은 상태다.
        rig.rotation = Quaternion.Euler(20f, 130f, -10f);
        for (int i = 0; i < 3; i++) rig.Step(Frame);
        Assert.Greater(rig.AngleFromRest(), 1f);
        TailChainLogic.Reset(rig.state, rig.Normal, rig.restWorld);
        Assert.Less(rig.AngleFromRest(), 1e-2f);
        Assert.AreEqual(0f, rig.state.carry, 0f);
        for (int k = 0; k < Nodes; k++) Assert.AreEqual(0f, rig.state.angularVelocities[k].magnitude, 0f, "reset velocity " + k);
    }

    [Test]
    public void FixedSteps_AreTaken_AndLongFramesAreCapped()
    {
        var rig = new Rig();
        Assert.AreEqual(0, rig.Step(1f / 240f)); // 반 걸음: 남겨 둔다
        Assert.AreEqual(1, rig.Step(1f / 240f));
        Assert.AreEqual(2, rig.Step(Frame));
        Assert.AreEqual(4, rig.Step(1f / 30f));
        Assert.AreEqual(8, rig.Step(0.2f)); // 24걸음 치 시간: 8걸음만 밟고 나머지는 버린다
        Assert.AreEqual(0f, rig.state.carry, 1e-6f);
    }

    [Test]
    public void LargeDelta_DoesNotDiverge()
    {
        var rig = new Rig();
        for (int i = 0; i < 60; i++)
        {
            rig.rotation = WildRotation(i * 3);
            int steps = rig.Step(0.2f);
            Assert.LessOrEqual(steps, Tuning.maxSteps);
            for (int k = 0; k <= Nodes; k++) Assert.IsTrue(Finite(rig.positions[k]), "position " + k);
            for (int k = 0; k < Nodes; k++)
            {
                Assert.IsTrue(Finite(rig.state.directions[k]), "direction " + k);
                Assert.IsTrue(Finite(rig.state.angularVelocities[k]), "velocity " + k);
                Assert.AreEqual(1f, rig.state.directions[k].magnitude, 1e-3f, "unit " + k);
            }
        }
    }

    [Test]
    public void RestSegments_Shrink_WithShorterTail()
    {
        // 꼬리가 덜 자랐으면 쉬는 자세의 마디 길이가 그만큼 짧다.
        BallCatLook look = Look;
        var half = new Vector3[Nodes + 1];
        var full = new Vector3[Nodes + 1];
        BallCatLogic.TailRestPoints(look, Vector3.back, 0.5f, half);
        BallCatLogic.TailRestPoints(look, Vector3.back, 1f, full);
        for (int i = 1; i < full.Length; i++)
        {
            Assert.AreEqual(look.tailLength / Nodes, (full[i] - full[i - 1]).magnitude, 1e-4f);
            Assert.AreEqual(look.tailLength * 0.5f / Nodes, (half[i] - half[i - 1]).magnitude, 1e-4f);
        }
    }

    [Test]
    public void TailMesh_AlongRestChain_MatchesGrownTail()
    {
        // 쉬는 자세의 사슬을 따라 놓은 메시는 곧은 꼬리(말림 0)에서 TailMesh와 같고, 휜 사슬에서도 값이 온전하다.
        BallCatLook look = Look;
        look.tailCurl = 0f;
        var points = new Vector3[Nodes + 1];
        var data = new BallCatMeshData
        {
            vertices = new Vector3[BallCatLogic.TailVertexCount],
            normals = new Vector3[BallCatLogic.TailVertexCount],
            triangles = BallCatLogic.TailTriangles(),
        };
        foreach (float grow in new[] { 0.3f, 1f })
        {
            BallCatLogic.TailRestPoints(look, Vector3.back, grow, points);
            BallCatLogic.WriteTailAlong(look, Vector3.back, points, grow, data);
            BallCatMeshData expected = BallCatLogic.TailMesh(look, Vector3.back, grow);
            for (int i = 0; i < data.vertices.Length; i++)
                Assert.Less((data.vertices[i] - expected.vertices[i]).magnitude, 1e-3f, "vertex " + i);
        }

        BallCatLook curled = Look;
        BallCatLogic.TailRestPoints(curled, new Vector3(0.3f, -0.2f, 0.9f), 1f, points);
        for (int i = 1; i < points.Length; i++) points[i] += Vector3.right * (0.05f * i * i); // 옆으로 휜 사슬
        BallCatLogic.WriteTailAlong(curled, new Vector3(0.3f, -0.2f, 0.9f), points, 1f, data);
        for (int i = 0; i < data.vertices.Length; i++)
        {
            Vector3 p = data.vertices[i], n = data.normals[i];
            Assert.IsTrue(Finite(p), "vertex " + i);
            Assert.AreEqual(1f, n.magnitude, 0.001f, "normal " + i);
        }
        // 끝 점은 마지막 마디 가까이에 있다.
        Assert.Less((data.vertices[BallCatLogic.TailVertexCount - 1] - points[points.Length - 1]).magnitude, curled.tailRadius);
    }
}
