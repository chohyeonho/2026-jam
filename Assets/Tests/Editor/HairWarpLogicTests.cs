using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// 털 방향대로 배경을 미는 셈(HairWarpLogic)의 EditMode 시험.
/// 화면 가운데 (0.9, 0.5)에 반지름 0.2인 공이 있고, 둘레 표본 넷이 모두 오른쪽으로 민다고 놓는다.
/// </summary>
public class HairWarpLogicTests
{
    static readonly Vector2 Center = new Vector2(0.9f, 0.5f);
    const float Radius = 0.2f;
    const float Reach = 1.2f;

    static HairWarpSample[] RightwardRing()
    {
        return new[]
        {
            new HairWarpSample(Center + new Vector2(Radius, 0f), Vector2.right),
            new HairWarpSample(Center + new Vector2(0f, Radius), Vector2.right),
            new HairWarpSample(Center + new Vector2(-Radius, 0f), Vector2.right),
            new HairWarpSample(Center + new Vector2(0f, -Radius), Vector2.right),
        };
    }

    static Vector2 At(float away, float amount, float cell = 0f)
    {
        HairWarpSample[] ring = RightwardRing();
        Vector2 point = Center + new Vector2(Radius + away, 0f);
        return HairWarpLogic.Displacement(point, Center, Radius, Reach, amount, ring, ring.Length, cell);
    }

    [Test]
    public void Amount_IsWeakestAtProgressZero_AndStrongestAtOne()
    {
        float weakest = HairWarpLogic.Amount(true, 0.18f, 0f);
        float strongest = HairWarpLogic.Amount(true, 0.18f, 1f);

        Assert.AreEqual(0f, weakest, 1e-6f); // 처음에는 전혀 휘지 않는다
        Assert.AreEqual(0.18f, strongest, 1e-6f);
        float before = weakest;
        for (int i = 1; i <= 10; i++)
        {
            float now = HairWarpLogic.Amount(true, 0.18f, i / 10f);
            Assert.Greater(now, before);
            before = now;
        }
        // 0~1 밖의 진행값은 끝 값에 머문다.
        Assert.AreEqual(weakest, HairWarpLogic.Amount(true, 0.18f, -1f), 1e-6f);
        Assert.AreEqual(strongest, HairWarpLogic.Amount(true, 0.18f, 2f), 1e-6f);
    }

    [Test]
    public void Displacement_GrowsWithProgress()
    {
        float atZero = At(0.02f, HairWarpLogic.Amount(true, 0.18f, 0f)).magnitude;
        float atOne = At(0.02f, HairWarpLogic.Amount(true, 0.18f, 1f)).magnitude;

        Assert.Greater(atOne, atZero);
    }

    [Test]
    public void Displacement_FarPointMovesLessThanNearPoint()
    {
        float amount = HairWarpLogic.Amount(true, 0.18f, 1f);
        float near = At(0.02f, amount).magnitude;
        float far = At(0.18f, amount).magnitude;

        Assert.Greater(near, 0f);
        Assert.Greater(far, 0f);
        Assert.Less(far, near);
    }

    [Test]
    public void Displacement_IsZeroPastTheReach()
    {
        float amount = HairWarpLogic.Amount(true, 0.18f, 1f);

        Assert.AreEqual(0f, At(Reach * Radius, amount).magnitude, 1e-6f);
        Assert.AreEqual(0f, At(Reach * Radius + 0.01f, amount).magnitude);
        Assert.AreEqual(0f, At(Reach * Radius + 0.3f, amount).magnitude);
        Assert.AreEqual(0f, HairWarpLogic.Falloff(1f, 1f));
        Assert.AreEqual(1f, HairWarpLogic.Falloff(0f, 1f), 1e-6f);
    }

    [Test]
    public void Displacement_IsZeroWhenTurnedOff()
    {
        float amount = HairWarpLogic.Amount(false, 0.18f, 1f);

        Assert.AreEqual(0f, amount);
        Assert.AreEqual(Vector2.zero, At(0.02f, amount));
    }

    [Test]
    public void Displacement_FollowsTheNearestRimSample()
    {
        // 오른쪽 표본은 위로, 왼쪽 표본은 아래로 민다. 오른쪽 곁의 점은 위로, 왼쪽 곁의 점은 아래로 밀린다.
        var ring = new[]
        {
            new HairWarpSample(Center + new Vector2(Radius, 0f), Vector2.up),
            new HairWarpSample(Center + new Vector2(-Radius, 0f), Vector2.down),
        };
        Vector2 right = HairWarpLogic.Displacement(Center + new Vector2(Radius + 0.02f, 0f), Center, Radius, Reach, 0.18f, ring, ring.Length, 0f);
        Vector2 left = HairWarpLogic.Displacement(Center - new Vector2(Radius + 0.02f, 0f), Center, Radius, Reach, 0.18f, ring, ring.Length, 0f);

        Assert.Greater(right.y, 0f);
        Assert.Less(left.y, 0f);
    }

    [Test]
    public void Displacement_StepsByWholeCells_WhenCellIsGiven()
    {
        float amount = HairWarpLogic.Amount(true, 0.18f, 1f);
        float cell = HairWarpLogic.CellSize(16f / 9f);
        Vector2 smooth = At(0.02f, amount);
        Vector2 stepped = At(0.02f, amount, cell);

        float cells = stepped.x / cell;
        Assert.AreEqual(Mathf.Round(cells), cells, 1e-3f);
        Assert.LessOrEqual(Mathf.Abs(stepped.x - smooth.x), cell * 0.5f + 1e-6f);
    }

    [Test]
    public void FacingWeight_RisesWithoutAJump()
    {
        Assert.AreEqual(0f, HairWarpLogic.FacingWeight(-0.2f, 0.1f));
        Assert.AreEqual(0f, HairWarpLogic.FacingWeight(0f, 0.1f));
        Assert.AreEqual(1f, HairWarpLogic.FacingWeight(0.1f, 0.1f), 1e-6f);
        Assert.AreEqual(1f, HairWarpLogic.FacingWeight(0.5f, 0.1f), 1e-6f);
        float before = 0f;
        for (int i = 1; i <= 20; i++)
        {
            float now = HairWarpLogic.FacingWeight(i * 0.005f, 0.1f);
            Assert.GreaterOrEqual(now, before);
            Assert.Less(now - before, 0.1f); // 한 걸음에 크게 뛰지 않는다
            before = now;
        }
    }

    [Test]
    public void RimNormal_StaysOnTheSideTheCameraSees()
    {
        Vector3 toCamera = Vector3.back;
        Vector3 right = Vector3.right;
        Vector3 up = Vector3.up;
        for (int i = 0; i < 24; i++)
        {
            Vector3 normal = HairWarpLogic.RimNormal(i, 24, toCamera, right, up, 0.25f, 0.12f);
            Assert.AreEqual(1f, normal.magnitude, 1e-5f);
            Assert.AreEqual(0.37f, Vector3.Dot(normal, toCamera), 1e-5f);
        }
    }
}
