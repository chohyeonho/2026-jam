// ArrowGuideLogic(화살표 겹의 판정) EditMode 테스트. asmdef 없이 Editor 폴더의 기본 편집기 어셈블리에 둔다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class ArrowGuideLogicTests
{
    static readonly Vector3 Tail = Vector3.back;
    static readonly Vector3 Place = Vector3.right; // 이 자리의 꼬리 쪽 방향은 (0, 0, -1)이다.

    static Vector3 GrainAt(float degreesFromTailward) => Quaternion.AngleAxis(degreesFromTailward, Place) * Vector3.back;

    [Test]
    public void ArrowGuide_TailwardIsGreatCircleTangent()
    {
        Assert.IsTrue(ArrowGuideLogic.TryTailward(Place, Tail, out Vector3 direction));
        Assert.Less(Vector3.Angle(direction, Vector3.back), 0.01f);
        Assert.AreEqual(0f, Vector3.Dot(direction, Place), 1e-5f);
    }

    [Test]
    public void ArrowGuide_NoArrowWhereGrainFacesTail()
    {
        Assert.IsFalse(ArrowGuideLogic.Next(false, Place, GrainAt(0f), 1f, Tail));
        Assert.IsFalse(ArrowGuideLogic.Next(true, Place, GrainAt(20f), 1f, Tail));
    }

    [Test]
    public void ArrowGuide_ArrowWhereGrainFacesAway()
    {
        Assert.IsTrue(ArrowGuideLogic.Next(false, Place, GrainAt(180f), 1f, Tail));
        Assert.IsTrue(ArrowGuideLogic.Next(false, Place, GrainAt(90f), 1f, Tail));
    }

    [Test]
    public void ArrowGuide_KeepsStateBetweenThresholds()
    {
        float between = (ArrowGuideLogic.ShowAngleDegrees + ArrowGuideLogic.HideAngleDegrees) * 0.5f;
        Assert.Less(ArrowGuideLogic.HideAngleDegrees, ArrowGuideLogic.ShowAngleDegrees);
        Assert.AreEqual(between, ArrowGuideLogic.AngleFromTailward(Place, GrainAt(between), 1f, Tail), 0.01f);
        Assert.IsFalse(ArrowGuideLogic.Next(false, Place, GrainAt(between), 1f, Tail));
        Assert.IsTrue(ArrowGuideLogic.Next(true, Place, GrainAt(between), 1f, Tail));
    }

    [Test]
    public void ArrowGuide_NoArrowWhereDirectionIsUndefined()
    {
        // 장 벡터가 0에 가깝다(털이 뾰족하게 솟는 지점 둘레).
        Assert.IsFalse(ArrowGuideLogic.Next(true, Place, GrainAt(180f) * 0.1f, 1f, Tail));
        Assert.IsFalse(ArrowGuideLogic.Next(true, Place, Vector3.zero, 1f, Tail));
        // 꼬리와 그 맞은편 가까이.
        Vector3 nearTail = Quaternion.AngleAxis(5f, Vector3.up) * Tail;
        Vector3 nearOpposite = Quaternion.AngleAxis(5f, Vector3.up) * -Tail;
        Assert.IsFalse(ArrowGuideLogic.Next(true, nearTail, Vector3.up, 1f, Tail));
        Assert.IsFalse(ArrowGuideLogic.Next(true, nearOpposite, Vector3.up, 1f, Tail));
    }

    [Test]
    public void ArrowGuide_FibonacciPointsAreOnUnitSphere()
    {
        Vector3[] points = ArrowGuideLogic.FibonacciPoints(80);
        Assert.AreEqual(80, points.Length);
        Vector3 sum = Vector3.zero;
        foreach (Vector3 p in points)
        {
            Assert.AreEqual(1f, p.magnitude, 1e-4f);
            sum += p;
        }
        Assert.Less((sum / points.Length).magnitude, 0.05f);
    }
}
