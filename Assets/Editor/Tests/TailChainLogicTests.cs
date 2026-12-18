// 꼬리 사슬 셈(TailChainLogic)과 사슬을 따라 놓는 꼬리 메시(BallCatLogic.WriteTailAlong)를 확인한다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class TailChainLogicTests
{
    const int Segments = 5;
    const float SegmentLength = 0.18f;
    const float Step = 1f / 60f;

    static BallCatLook Look => BallCatLook.Default;

    // 뿌리 둘레로 degrees만큼 돌린 곧은 쉬는 자세.
    static Vector3[] RestTurned(Vector3 root, float degrees)
    {
        Vector3 direction = Quaternion.AngleAxis(degrees, Vector3.up) * Vector3.back;
        return TailChainLogic.StraightRest(root, direction, SegmentLength, Segments);
    }

    static void AssertLinkLengths(Vector3[] positions, Vector3[] rest)
    {
        Assert.AreEqual(0f, (positions[0] - rest[0]).magnitude, 1e-5f, "root");
        for (int i = 1; i < positions.Length; i++)
            Assert.AreEqual((rest[i] - rest[i - 1]).magnitude, (positions[i] - positions[i - 1]).magnitude, 1e-4f, "link " + i);
    }

    [Test]
    public void Defaults_AreTheMiddleValues()
    {
        Assert.AreEqual(5, Look.tailNodes);
        Assert.AreEqual(180f, Look.tailStiffness, 1e-4f);
        Assert.AreEqual(10f, Look.tailDamping, 1e-4f);
    }

    [Test]
    public void Chain_AtRest_StaysAtRest()
    {
        Vector3[] rest = RestTurned(new Vector3(0.2f, 0.1f, -0.9f), 0f);
        var positions = new Vector3[rest.Length];
        var velocities = new Vector3[rest.Length];
        TailChainLogic.Reset(positions, velocities, rest);
        for (int i = 0; i < 120; i++) TailChainLogic.Step(positions, velocities, rest, Look.tailStiffness, Look.tailDamping, Step);
        Assert.Less(TailChainLogic.MaxOffset(positions, rest), 1e-4f);
    }

    [Test]
    public void Chain_Settles_WhenRootStops()
    {
        // 공이 50도 돈 뒤 멈췄다: 사슬은 옛 자세에서 시작해 1.5초 안에 새 쉬는 자세의 0.02 안으로 가라앉는다.
        Vector3 root = Vector3.zero;
        Vector3[] rest = RestTurned(root, 0f);
        var positions = RestTurned(root, 50f);
        var velocities = new Vector3[rest.Length];
        float start = TailChainLogic.MaxOffset(positions, rest);
        Assert.Greater(start, 0.5f);
        float peakAfterHalfSecond = 0f;
        for (int i = 0; i < 90; i++)
        {
            TailChainLogic.Step(positions, velocities, rest, Look.tailStiffness, Look.tailDamping, Step);
            AssertLinkLengths(positions, rest);
            if (i >= 30) peakAfterHalfSecond = Mathf.Max(peakAfterHalfSecond, TailChainLogic.MaxOffset(positions, rest));
        }
        Assert.Less(TailChainLogic.MaxOffset(positions, rest), 0.02f);
        // 너무 흐물거리지 않는다: 0.5초 뒤로는 처음 벗어난 거리의 4분의 1을 넘지 않는다.
        Assert.Less(peakAfterHalfSecond, start * 0.25f);
        for (int i = 1; i < velocities.Length; i++) Assert.Less(velocities[i].magnitude, 0.2f, "velocity " + i);
    }

    [Test]
    public void Chain_Swings_ButNotForLong()
    {
        // 한두 번 흔들린다: 끝이 쉬는 자세를 한 번은 넘어가지만(너무 뻣뻣하지 않다) 넘어간 거리는 처음의 절반보다 작다.
        Vector3[] rest = RestTurned(Vector3.zero, 0f);
        var positions = RestTurned(Vector3.zero, 50f);
        var velocities = new Vector3[rest.Length];
        int tip = rest.Length - 1;
        float startSide = positions[tip].x - rest[tip].x;
        float farthestPast = 0f;
        for (int i = 0; i < 90; i++)
        {
            TailChainLogic.Step(positions, velocities, rest, Look.tailStiffness, Look.tailDamping, Step);
            float side = (positions[tip].x - rest[tip].x) / startSide; // 처음 쪽이 +, 넘어가면 -
            farthestPast = Mathf.Min(farthestPast, side);
        }
        Assert.Less(farthestPast, -0.005f);
        Assert.Greater(farthestPast, -0.5f);
    }

    [Test]
    public void LinkLengths_AreKept_WhileRootMoves()
    {
        var positions = RestTurned(Vector3.zero, 0f);
        var velocities = new Vector3[positions.Length];
        for (int i = 0; i < 120; i++)
        {
            // 뿌리가 돌면서 옮겨 가고, 프레임 길이도 들쭉날쭉하다.
            Vector3 root = new Vector3(Mathf.Sin(i * 0.2f), 0.3f * Mathf.Cos(i * 0.13f), i * 0.01f);
            Vector3[] rest = RestTurned(root, i * 7f);
            float dt = i % 7 == 0 ? 0.2f : (i % 3 == 0 ? 1f / 30f : Step);
            TailChainLogic.Step(positions, velocities, rest, Look.tailStiffness, Look.tailDamping, dt);
            AssertLinkLengths(positions, rest);
            for (int k = 0; k < positions.Length; k++)
                Assert.IsTrue(float.IsFinite(positions[k].x) && float.IsFinite(positions[k].y) && float.IsFinite(positions[k].z), "finite " + k);
        }
    }

    [Test]
    public void LinkLengths_Shrink_WithShorterTail()
    {
        // 꼬리가 덜 자랐으면 쉬는 자세의 마디 사이 길이가 그만큼 짧고, 사슬도 그 길이를 따른다.
        BallCatLook look = Look;
        var half = new Vector3[look.tailNodes + 1];
        var full = new Vector3[look.tailNodes + 1];
        BallCatLogic.TailRestPoints(look, Vector3.back, 0.5f, half);
        BallCatLogic.TailRestPoints(look, Vector3.back, 1f, full);
        for (int i = 1; i < full.Length; i++)
        {
            Assert.AreEqual(look.tailLength / look.tailNodes, (full[i] - full[i - 1]).magnitude, 1e-4f);
            Assert.AreEqual(look.tailLength * 0.5f / look.tailNodes, (half[i] - half[i - 1]).magnitude, 1e-4f);
        }
        var positions = (Vector3[])full.Clone();
        var velocities = new Vector3[full.Length];
        TailChainLogic.Step(positions, velocities, half, look.tailStiffness, look.tailDamping, Step);
        AssertLinkLengths(positions, half);
    }

    [Test]
    public void Tip_LagsBehind_WhenRootTurnsSuddenly()
    {
        // 공이 한 프레임에 60도 돌았다: 뿌리는 바로 붙고, 끝은 뿌리 쪽 마디보다 쉬는 자세에서 훨씬 멀리 뒤처져 있다.
        Vector3 root = new Vector3(0f, 0f, -0.9f);
        var positions = RestTurned(root, 0f);
        var velocities = new Vector3[positions.Length];
        Vector3[] rest = RestTurned(root, 60f);
        TailChainLogic.Step(positions, velocities, rest, Look.tailStiffness, Look.tailDamping, Step);
        int tip = rest.Length - 1;
        float tipOffset = (positions[tip] - rest[tip]).magnitude;
        float firstOffset = (positions[1] - rest[1]).magnitude;
        Assert.AreEqual(0f, (positions[0] - rest[0]).magnitude, 1e-5f);
        Assert.Greater(tipOffset, SegmentLength * Segments * 0.5f);
        Assert.Greater(tipOffset, firstOffset * 2f);
        // 뻣뻣할수록 덜 뒤처진다.
        var stiffPositions = RestTurned(root, 0f);
        var stiffVelocities = new Vector3[positions.Length];
        var softPositions = RestTurned(root, 0f);
        var softVelocities = new Vector3[positions.Length];
        for (int i = 0; i < 6; i++)
        {
            TailChainLogic.Step(stiffPositions, stiffVelocities, rest, 600f, 40f, Step);
            TailChainLogic.Step(softPositions, softVelocities, rest, 40f, 3f, Step);
        }
        Assert.Less((stiffPositions[tip] - rest[tip]).magnitude, (softPositions[tip] - rest[tip]).magnitude);
    }

    [Test]
    public void TailMesh_AlongRestChain_MatchesGrownTail()
    {
        // 쉬는 자세의 사슬을 따라 놓은 메시는 곧은 꼬리(말림 0)에서 TailMesh와 같고, 휜 사슬에서도 값이 온전하다.
        BallCatLook look = Look;
        look.tailCurl = 0f;
        var points = new Vector3[look.tailNodes + 1];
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
            Assert.IsTrue(float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z), "vertex " + i);
            Assert.AreEqual(1f, n.magnitude, 0.001f, "normal " + i);
        }
        // 끝 점은 마지막 마디 가까이에 있다.
        Assert.Less((data.vertices[BallCatLogic.TailVertexCount - 1] - points[points.Length - 1]).magnitude, curled.tailRadius);
    }
}
