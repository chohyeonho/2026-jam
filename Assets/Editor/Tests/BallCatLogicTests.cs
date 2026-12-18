// 공 모양 고양이의 귀와 꼬리 셈(BallCatLogic)과 생김새 본보기(BallCatLook)를 확인한다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class BallCatLogicTests
{
    const float Tolerance = 0.0001f;

    static BallCatLook[] Looks() => new[] { BallCatLook.Default, BallCatLook.Chubby, BallCatLook.Slim };

    static void AssertMeshSound(BallCatMeshData data, int expectedVertices)
    {
        Assert.AreEqual(expectedVertices, data.vertices.Length);
        Assert.AreEqual(data.vertices.Length, data.normals.Length);
        Assert.AreEqual(0, data.triangles.Length % 3);
        Assert.Greater(data.triangles.Length, 0);
        for (int i = 0; i < data.vertices.Length; i++)
        {
            Vector3 p = data.vertices[i], n = data.normals[i];
            Assert.IsTrue(float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z), "vertex " + i);
            Assert.IsTrue(float.IsFinite(n.x) && float.IsFinite(n.y) && float.IsFinite(n.z), "normal " + i);
            Assert.AreEqual(1f, n.magnitude, 0.001f, "normal length " + i);
        }
        for (int i = 0; i < data.triangles.Length; i++)
        {
            Assert.GreaterOrEqual(data.triangles[i], 0);
            Assert.Less(data.triangles[i], data.vertices.Length);
        }
        // 겉이 밖을 본다: 삼각형의 면 법선이 세 정점 법선의 합과 같은 쪽이다.
        for (int i = 0; i < data.triangles.Length; i += 3)
        {
            int a = data.triangles[i], b = data.triangles[i + 1], c = data.triangles[i + 2];
            Vector3 face = Vector3.Cross(data.vertices[b] - data.vertices[a], data.vertices[c] - data.vertices[a]);
            Assert.Greater(Vector3.Dot(face, data.normals[a] + data.normals[b] + data.normals[c]), 0f, "triangle " + i / 3);
        }
    }

    [Test]
    public void Ears_AreMirrored_AndOnUpperHalf()
    {
        foreach (BallCatLook look in Looks())
        {
            Vector3 left = BallCatLogic.EarDirection(look, -1);
            Vector3 right = BallCatLogic.EarDirection(look, 1);
            Assert.AreEqual(1f, left.magnitude, Tolerance);
            Assert.AreEqual(-left.x, right.x, Tolerance);
            Assert.AreEqual(left.y, right.y, Tolerance);
            Assert.AreEqual(left.z, right.z, Tolerance);
            Assert.Less(left.x, 0f);
            Assert.Greater(right.x, 0f);
            Assert.Greater(left.y, 0f); // 위쪽 반구
            Assert.Less(left.z, 0f); // 앞(-z)으로 기운다
        }
    }

    [Test]
    public void EarsMesh_IsFinite_AndIndicesInRange()
    {
        foreach (BallCatLook look in Looks())
        {
            BallCatMeshData data = BallCatLogic.EarsMesh(look);
            AssertMeshSound(data, BallCatLogic.EarVertexCount * 2);
            // 꼭짓점은 구 밖에, 밑면 둘레는 구 안에 묻혀 있다.
            Assert.Greater(data.vertices[BallCatLogic.EarVertexCount - 1].magnitude, 1f);
            Assert.Less(data.vertices[0].magnitude, 1f);
        }
    }

    [Test]
    public void TailMesh_IsFinite_AndIndicesInRange()
    {
        Vector3[] tails = { Vector3.back, Vector3.forward, Vector3.up, Vector3.down, new Vector3(0.3f, -0.2f, 0.9f), Vector3.zero };
        foreach (BallCatLook look in Looks())
        {
            foreach (Vector3 tail in tails)
            {
                BallCatMeshData data = BallCatLogic.TailMesh(look, tail);
                AssertMeshSound(data, BallCatLogic.TailVertexCount);
            }
        }
        // 뿌리는 구 겉보다 안쪽이고, 끝은 뿌리에서 꼬리 방향으로 나가며 위로 말린다.
        Vector3 root = BallCatLogic.TailRoot(Vector3.forward);
        Assert.Less(root.magnitude, 1f);
        BallCatMeshData straight = BallCatLogic.TailMesh(BallCatLook.Default, Vector3.forward);
        Vector3 tip = straight.vertices[BallCatLogic.TailVertexCount - 1];
        Assert.Greater(tip.z, 0f);
        Assert.Greater(tip.y, 0f);
    }

    [Test]
    public void TailPop_StartsAtZero_Overshoots_EndsAtOne()
    {
        Assert.AreEqual(0f, BallCatLogic.TailPop(0f), Tolerance);
        Assert.AreEqual(0f, BallCatLogic.TailPop(-1f), Tolerance);
        Assert.AreEqual(1f, BallCatLogic.TailPop(BallCatLogic.TailPopSeconds), Tolerance);
        Assert.AreEqual(1f, BallCatLogic.TailPop(10f), Tolerance);
        float peak = 0f;
        for (int i = 0; i <= 100; i++)
            peak = Mathf.Max(peak, BallCatLogic.TailPop(BallCatLogic.TailPopSeconds * i / 100f));
        Assert.Greater(peak, 1.02f);
        Assert.Less(peak, 1.25f);
    }

    [Test]
    public void Presets_Differ()
    {
        BallCatLook d = BallCatLook.Default, c = BallCatLook.Chubby, s = BallCatLook.Slim;
        Assert.AreEqual(1f, d.bodyScale, Tolerance);
        Assert.AreEqual(1.15f, c.bodyScale, Tolerance);
        Assert.AreEqual(0.9f, s.bodyScale, Tolerance);
        Assert.AreNotEqual(d.name, c.name);
        Assert.AreNotEqual(d.name, s.name);
        Assert.AreNotEqual(c.name, s.name);
        Assert.Less(c.earHeight, d.earHeight);
        Assert.Greater(s.earHeight, d.earHeight);
        Assert.Less(c.tailLength, d.tailLength);
        Assert.Greater(c.tailRadius, d.tailRadius);
        Assert.Greater(s.tailLength, d.tailLength);
        Assert.Less(s.tailRadius, d.tailRadius);
        Assert.AreNotSame(BallCatLook.Default, BallCatLook.Default); // 부를 때마다 새 묶음
    }

    [Test]
    public void TailScale_IsZeroAtStart_AndOneAfterClear()
    {
        // 시작 때(끝 조건이 차기 전)는 꼬리가 없다.
        Assert.AreEqual(0f, BallCatLogic.TailScale(false, 0f), Tolerance);
        Assert.AreEqual(0f, BallCatLogic.TailScale(false, 10f), Tolerance);
        // 끝 조건이 찬 순간에는 0에서 시작하고, 0.35초부터 꼬리가 다 나와 있다.
        Assert.AreEqual(0f, BallCatLogic.TailScale(true, 0f), Tolerance);
        Assert.AreEqual(1f, BallCatLogic.TailScale(true, BallCatLogic.TailPopSeconds), Tolerance);
        Assert.AreEqual(1f, BallCatLogic.TailScale(true, 5f), Tolerance);
    }

    [Test]
    public void BallLook_MakesNoEarMesh_ButKeepsTail()
    {
        BallCatLook ball = BallCatLook.Ball;
        Assert.IsFalse(ball.ears);
        Assert.IsTrue(BallCatLook.Default.ears);
        BallCatMeshData ears = BallCatLogic.EarsMesh(ball);
        Assert.AreEqual(0, ears.vertices.Length);
        Assert.AreEqual(0, ears.normals.Length);
        Assert.AreEqual(0, ears.triangles.Length);
        AssertMeshSound(BallCatLogic.TailMesh(ball, Vector3.back), BallCatLogic.TailVertexCount);
        Assert.AreEqual("Ball", BallCatLook.ForBallScene("HairyBallSandbox").name);
        Assert.AreEqual("Default", BallCatLook.ForBallScene("BallCatSandbox").name);
    }

    [Test]
    public void ForScene_PicksPresetByName()
    {
        Assert.IsNull(BallCatLook.ForScene("HairyBallSandbox"));
        Assert.IsNull(BallCatLook.ForScene(null));
        Assert.AreEqual("Default", BallCatLook.ForScene("BallCatSandbox").name);
        Assert.AreEqual("Chubby", BallCatLook.ForScene("BallCatSandboxChubby").name);
        Assert.AreEqual("Slim", BallCatLook.ForScene("BallCatSlim").name);
    }
}
