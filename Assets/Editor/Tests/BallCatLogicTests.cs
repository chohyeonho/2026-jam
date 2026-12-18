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
    public void TailLength_IsProportionalToAchievement()
    {
        foreach (BallCatLook look in Looks())
        {
            Assert.AreEqual(0f, BallCatLogic.TailLength(look, 0f), Tolerance);
            Assert.AreEqual(look.tailLength * 0.5f, BallCatLogic.TailLength(look, 0.5f), Tolerance);
            Assert.AreEqual(look.tailLength, BallCatLogic.TailLength(look, 1f), Tolerance);
            // 범위 밖 달성도는 0과 1로 자른다.
            Assert.AreEqual(0f, BallCatLogic.TailLength(look, -1f), Tolerance);
            Assert.AreEqual(look.tailLength, BallCatLogic.TailLength(look, 2f), Tolerance);
        }
    }

    [Test]
    public void TailMesh_GrowsFromRoot_WithAchievement()
    {
        // 곧은 꼬리(말림 0)에서 끝 점까지의 거리가 길이 몫만큼 는다. 뿌리 고리는 원점 둘레에 그대로 있다.
        BallCatLook look = BallCatLook.Default;
        look.tailCurl = 0f;
        int tip = BallCatLogic.TailVertexCount - 1;
        float half = BallCatLogic.TailMesh(look, Vector3.back, 0.5f).vertices[tip].magnitude;
        float full = BallCatLogic.TailMesh(look, Vector3.back, 1f).vertices[tip].magnitude;
        Assert.Greater(half, look.tailLength * 0.5f - Tolerance);
        Assert.Less(half, look.tailLength * 0.5f + look.tailRadius);
        Assert.Greater(full, look.tailLength - Tolerance);
        Assert.Greater(full, half + look.tailLength * 0.4f);
        foreach (float grow in new[] { 0.05f, 0.5f, 1f })
        {
            BallCatMeshData data = BallCatLogic.TailMesh(look, Vector3.back, grow);
            AssertMeshSound(data, BallCatLogic.TailVertexCount);
            Vector3 rootCenter = Vector3.zero;
            for (int i = 0; i < BallCatLogic.TailSides; i++) rootCenter += data.vertices[i];
            Assert.Less((rootCenter / BallCatLogic.TailSides).magnitude, 0.001f);
        }
        // 굵기 몫은 0과 1 사이에서 줄지 않고, 다 자라면 1이다.
        Assert.AreEqual(BallCatLogic.TailThinShare, BallCatLogic.TailThickness(0f), Tolerance);
        Assert.AreEqual(1f, BallCatLogic.TailThickness(1f), Tolerance);
        Assert.LessOrEqual(BallCatLogic.TailThickness(0.1f), BallCatLogic.TailThickness(0.2f));
    }

    [Test]
    public void TailFollow_ApproachesTarget_WithoutOvershoot()
    {
        // 올라갈 때: 늘 가까워지고 목표를 넘지 않으며, 끝내 목표에 닿는다.
        float value = 0f;
        for (int i = 0; i < 600; i++)
        {
            float next = BallCatLogic.TailFollow(value, 1f, 1f / 60f);
            Assert.GreaterOrEqual(next, value);
            Assert.LessOrEqual(next, 1f);
            value = next;
        }
        Assert.AreEqual(1f, value);
        // 시간 상수만큼 지나면 차이가 약 37%로 준다.
        Assert.AreEqual(1f - Mathf.Exp(-1f), BallCatLogic.TailFollow(0f, 1f, BallCatLogic.TailFollowSeconds), 0.001f);
        // 내려갈 때(달성도가 줄면 꼬리가 다시 들어간다)도 목표 아래로 내려가지 않는다.
        value = 1f;
        for (int i = 0; i < 600; i++)
        {
            float next = BallCatLogic.TailFollow(value, 0.3f, 1f / 60f);
            Assert.LessOrEqual(next, value);
            Assert.GreaterOrEqual(next, 0.3f);
            value = next;
        }
        Assert.AreEqual(0.3f, value);
        // 한 프레임이 아주 길어도 넘지 않고, 시간이 흐르지 않으면 그대로다.
        Assert.LessOrEqual(BallCatLogic.TailFollow(0f, 1f, 100f), 1f);
        Assert.AreEqual(0.4f, BallCatLogic.TailFollow(0.4f, 1f, 0f), Tolerance);
    }

    [Test]
    public void ForFloor_SecondFloorTurnsDefaultIntoSlim()
    {
        Assert.AreEqual("Default", BallCatLook.ForFloor(BallCatLook.Default, 1).name);
        Assert.AreEqual("Slim", BallCatLook.ForFloor(BallCatLook.Default, 2).name);
        Assert.AreEqual("Default", BallCatLook.ForFloor(BallCatLook.Default, 0).name);
        Assert.AreEqual("Chubby", BallCatLook.ForFloor(BallCatLook.Chubby, 2).name);
        Assert.AreEqual("Ball", BallCatLook.ForFloor(BallCatLook.Ball, 2).name);
        Assert.IsNull(BallCatLook.ForFloor(null, 2));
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
    public void Achievement_IsWhatHudShows()
    {
        // 달성도는 진척을 0~1로 자른 값이고 정리가 끝나면 1이다. 화면 글은 같은 값을 퍼센트로 적는다.
        Assert.AreEqual(0f, HairyBallGoal.AchievementOf(0f, false), Tolerance);
        Assert.AreEqual(0.5f, HairyBallGoal.AchievementOf(0.5f, false), Tolerance);
        Assert.AreEqual(1f, HairyBallGoal.AchievementOf(0.5f, true), Tolerance);
        Assert.AreEqual(1f, HairyBallGoal.AchievementOf(3f, false), Tolerance);
        Assert.AreEqual("꼬리 0%", ZeroHud.FormatGoal(0f, false));
        Assert.AreEqual("꼬리 50%", ZeroHud.FormatGoal(0.5f, false));
        Assert.AreEqual("꼬리 100%\n정리 끝", ZeroHud.FormatGoal(1f, true));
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
