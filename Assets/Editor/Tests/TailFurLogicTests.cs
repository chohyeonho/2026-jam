// 털 꼬리의 굵기 윤곽과 털 올의 셈(TailFurLogic)을 확인한다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class TailFurLogicTests
{
    const int FrameCount = 17;

    static BallCatLook[] Looks() => new[] { BallCatLook.Ball, BallCatLook.Default, BallCatLook.Chubby, BallCatLook.Slim };

    // 쉬는 자세의 꼬리 곡선(가운데, 진행 방향, 둘레 기준 축).
    static void RestFrames(BallCatLook look, Vector3 tailDirection, float grow, out Vector3[] centers, out Vector3[] tangents, out Vector3[] sides)
    {
        var points = new Vector3[8];
        BallCatLogic.TailRestPoints(look, tailDirection, grow, points);
        centers = new Vector3[FrameCount];
        tangents = new Vector3[FrameCount];
        sides = new Vector3[FrameCount];
        TailFurLogic.Frames(tailDirection, points, centers, tangents, sides);
    }

    static float Radius(BallCatLook look, float grow) => look.tailRadius * BallCatLogic.TailThickness(grow);

    [Test]
    public void Width_IsNearZeroAtTip()
    {
        TailFurTuning tuning = TailFurTuning.Default;
        Assert.Less(TailFurLogic.Width(tuning, 1f), 0.01f); // 뾰족하다
        // 가운데에서 끝으로 가며 줄어든다.
        float before = TailFurLogic.Width(tuning, tuning.midAt);
        for (int i = 1; i <= 20; i++)
        {
            float s = Mathf.Lerp(tuning.midAt, 1f, i / 20f);
            float width = TailFurLogic.Width(tuning, s);
            Assert.LessOrEqual(width, before + 1e-5f, "s " + s);
            before = width;
        }
    }

    [Test]
    public void Width_RootSpreadsAtLeastAsWideAsMiddle()
    {
        TailFurTuning tuning = TailFurTuning.Default;
        float root = TailFurLogic.Width(tuning, 0f);
        float middle = TailFurLogic.Width(tuning, tuning.midAt);
        Assert.AreEqual(tuning.rootWidth, root, 1e-4f);
        Assert.AreEqual(tuning.midWidth, middle, 1e-4f);
        Assert.GreaterOrEqual(root, middle);
        // 가운데는 복슬하게 굵다: 끝 쪽 4분의 3 자리보다 굵다.
        Assert.Greater(middle, TailFurLogic.Width(tuning, 0.85f));
        // 어디서도 음수가 아니다.
        for (int i = 0; i <= 50; i++) Assert.GreaterOrEqual(TailFurLogic.Width(tuning, i / 50f), 0f);
    }

    [Test]
    public void CoreTube_IsThinnerThanOutline_AndTapersToTip()
    {
        TailFurTuning tuning = TailFurTuning.Default;
        for (int i = 0; i <= 8; i++)
        {
            float s = i / 10f; // 끝 가까이는 바닥 굵기라 뺀다
            Assert.Less(TailFurLogic.CoreWidth(tuning, s), TailFurLogic.Width(tuning, s), "s " + s);
        }
        // 몸통 대롱 메시: 끝 고리가 뿌리 고리보다 훨씬 가늘다.
        BallCatLook look = BallCatLook.Default;
        look.tailCurl = 0f;
        BallCatMeshData data = BallCatLogic.TailMesh(look, Vector3.back, 1f);
        float rootRing = new Vector2(data.vertices[0].x, data.vertices[0].y).magnitude;
        int lastRing = BallCatLogic.TailSegments * BallCatLogic.TailSides;
        float tipRing = new Vector2(data.vertices[lastRing].x, data.vertices[lastRing].y).magnitude;
        Assert.Less(tipRing, rootRing * 0.2f);
    }

    [Test]
    public void Strands_LieFromRootTowardTip()
    {
        TailFurTuning tuning = TailFurTuning.Default;
        Vector3[] tails = { Vector3.back, Vector3.forward, Vector3.up, new Vector3(0.3f, -0.2f, 0.9f) };
        foreach (BallCatLook look in Looks())
        {
            foreach (Vector3 tail in tails)
            {
                foreach (float grow in new[] { 0.1f, 0.5f, 1f })
                {
                    RestFrames(look, tail, grow, out Vector3[] centers, out Vector3[] tangents, out Vector3[] sides);
                    int count = TailFurLogic.StrandCount(tuning, grow);
                    Assert.Greater(count, 0);
                    for (int i = 0; i < count; i++)
                    {
                        TailFurStrand strand = TailFurLogic.Strand(tuning, i, Radius(look, grow), grow, centers, tangents, sides);
                        Assert.AreEqual(1f, strand.direction.magnitude, 0.001f);
                        Assert.AreEqual(1f, strand.along.magnitude, 0.001f);
                        // 올 방향과 꼬리 진행 방향의 내적이 양수다(뿌리에서 끝 쪽으로 눕는다).
                        Assert.Greater(Vector3.Dot(strand.direction, strand.along), 0f, "strand " + i);
                        Assert.GreaterOrEqual(strand.s, 0f);
                        Assert.LessOrEqual(strand.s, 1f);
                        Assert.IsTrue(float.IsFinite(strand.tip.x) && float.IsFinite(strand.tip.y) && float.IsFinite(strand.tip.z));
                    }
                }
            }
        }
    }

    [Test]
    public void Strands_AreSameForSameInput()
    {
        TailFurTuning tuning = TailFurTuning.Default;
        BallCatLook look = BallCatLook.Default;
        int capacity = TailFurLogic.Capacity(tuning);
        var firstPositions = new Vector3[capacity * TailFurLogic.VertsPerStrand];
        var firstNormals = new Vector3[firstPositions.Length];
        var secondPositions = new Vector3[firstPositions.Length];
        var secondNormals = new Vector3[firstPositions.Length];
        RestFrames(look, Vector3.back, 0.7f, out Vector3[] centers, out Vector3[] tangents, out Vector3[] sides);
        int first = TailFurLogic.WriteStrands(tuning, Radius(look, 0.7f), 0.7f, centers, tangents, sides, firstPositions, firstNormals);
        RestFrames(look, Vector3.back, 0.7f, out centers, out tangents, out sides);
        int second = TailFurLogic.WriteStrands(tuning, Radius(look, 0.7f), 0.7f, centers, tangents, sides, secondPositions, secondNormals);
        Assert.AreEqual(first, second);
        for (int i = 0; i < firstPositions.Length; i++)
        {
            Assert.AreEqual(firstPositions[i], secondPositions[i], "position " + i);
            Assert.AreEqual(firstNormals[i], secondNormals[i], "normal " + i);
        }
        Assert.AreEqual(TailFurLogic.Hash01(37, 5), TailFurLogic.Hash01(37, 5));
        Assert.AreNotEqual(TailFurLogic.Hash01(37, 5), TailFurLogic.Hash01(38, 5));
    }

    [Test]
    public void NoStrands_WhenTailIsNotOut()
    {
        TailFurTuning tuning = TailFurTuning.Default;
        BallCatLook look = BallCatLook.Default;
        Assert.AreEqual(0, TailFurLogic.StrandCount(tuning, 0f));
        Assert.AreEqual(0, TailFurLogic.StrandCount(tuning, -1f));
        int capacity = TailFurLogic.Capacity(tuning);
        var positions = new Vector3[capacity * TailFurLogic.VertsPerStrand];
        var normals = new Vector3[positions.Length];
        for (int i = 0; i < positions.Length; i++) positions[i] = Vector3.one; // 앞서 쓴 값이 남아 있어도 지워진다
        RestFrames(look, Vector3.back, 0f, out Vector3[] centers, out Vector3[] tangents, out Vector3[] sides);
        Assert.AreEqual(0, TailFurLogic.WriteStrands(tuning, Radius(look, 0f), 0f, centers, tangents, sides, positions, normals));
        for (int i = 0; i < positions.Length; i++) Assert.AreEqual(Vector3.zero, positions[i], "position " + i);
    }

    [Test]
    public void Strands_GrowWithTail()
    {
        TailFurTuning tuning = TailFurTuning.Default;
        int capacity = TailFurLogic.Capacity(tuning);
        Assert.AreEqual(tuning.strandCount, capacity);
        int before = 0;
        foreach (float grow in new[] { 0.01f, 0.25f, 0.5f, 0.75f, 1f })
        {
            int count = TailFurLogic.StrandCount(tuning, grow);
            Assert.Greater(count, 0);
            Assert.GreaterOrEqual(count, before);
            Assert.LessOrEqual(count, capacity);
            before = count;
        }
        Assert.AreEqual(capacity, TailFurLogic.StrandCount(tuning, 1f));
        // 짧은 꼬리의 올은 다 자란 꼬리의 올보다 짧다.
        Assert.Less(TailFurLogic.LengthShare(0.05f), TailFurLogic.LengthShare(1f));
        Assert.AreEqual(1f, TailFurLogic.LengthShare(1f), 1e-4f);
        // 올 수를 0으로 두면 올이 없다.
        tuning.strandCount = 0;
        Assert.AreEqual(0, TailFurLogic.StrandCount(tuning, 1f));
    }

    [Test]
    public void Strands_PokeOutOfOutline()
    {
        // 곧은 꼬리(말림 0, 꼬리 방향 -z)에서 올 끝이 그 자리의 굵기 윤곽 밖으로 나온 올이 다섯에 하나보다 많다. 윤곽이 매끈한 선이 되지 않는다.
        TailFurTuning tuning = TailFurTuning.Default;
        BallCatLook look = BallCatLook.Default;
        look.tailCurl = 0f;
        RestFrames(look, Vector3.back, 1f, out Vector3[] centers, out Vector3[] tangents, out Vector3[] sides);
        float radius = Radius(look, 1f);
        int count = TailFurLogic.StrandCount(tuning, 1f);
        int outside = 0;
        for (int i = 0; i < count; i++)
        {
            TailFurStrand strand = TailFurLogic.Strand(tuning, i, radius, 1f, centers, tangents, sides);
            float fromAxis = new Vector2(strand.tip.x, strand.tip.y).magnitude;
            float at = Mathf.Clamp01(-strand.tip.z / look.tailLength);
            if (fromAxis > radius * TailFurLogic.Width(tuning, at)) outside++;
            // 올 뿌리는 윤곽 안쪽이다.
            float rootFromAxis = new Vector2(strand.root.x, strand.root.y).magnitude;
            Assert.LessOrEqual(rootFromAxis, radius * TailFurLogic.Width(tuning, strand.s) + 1e-3f, "root " + i);
        }
        Assert.Greater(outside, count / 5);
    }

    [Test]
    public void StaticData_MatchesFurStrandShader()
    {
        // 정점 색: r은 뿌리 0에서 끝 1, b는 0(솟는 털이 아님). 삼각형 번호는 제 올의 정점만 가리킨다.
        int capacity = 16;
        var colors = new Color[capacity * TailFurLogic.VertsPerStrand];
        var indices = new int[capacity * TailFurLogic.IndicesPerStrand];
        TailFurLogic.WriteStatic(capacity, colors, indices);
        for (int s = 0; s < capacity; s++)
        {
            int v = s * TailFurLogic.VertsPerStrand;
            Assert.AreEqual(0f, colors[v].r, 1e-5f);
            Assert.AreEqual(1f, colors[v + TailFurLogic.VertsPerStrand - 1].r, 1e-5f);
            Assert.AreEqual(0f, colors[v].b, 1e-5f);
            for (int k = 0; k < TailFurLogic.IndicesPerStrand; k++)
            {
                int index = indices[s * TailFurLogic.IndicesPerStrand + k];
                Assert.GreaterOrEqual(index, v);
                Assert.Less(index, v + TailFurLogic.VertsPerStrand);
            }
        }
    }
}
