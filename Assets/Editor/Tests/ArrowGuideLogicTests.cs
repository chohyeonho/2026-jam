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

    [Test]
    public void ArrowGuide_ScreenDirectionSnapsToEightWays()
    {
        Assert.AreEqual(0, ArrowGuideLogic.ScreenDirectionIndex(Vector2.right));
        Assert.AreEqual(1, ArrowGuideLogic.ScreenDirectionIndex(new Vector2(1f, 1f)));
        Assert.AreEqual(2, ArrowGuideLogic.ScreenDirectionIndex(Vector2.up));
        Assert.AreEqual(3, ArrowGuideLogic.ScreenDirectionIndex(new Vector2(-1f, 1f)));
        Assert.AreEqual(4, ArrowGuideLogic.ScreenDirectionIndex(Vector2.left));
        Assert.AreEqual(5, ArrowGuideLogic.ScreenDirectionIndex(new Vector2(-1f, -1f)));
        Assert.AreEqual(6, ArrowGuideLogic.ScreenDirectionIndex(Vector2.down));
        Assert.AreEqual(7, ArrowGuideLogic.ScreenDirectionIndex(new Vector2(1f, -1f)));
        // 22.5도 경계 안쪽은 가까운 쪽으로 간다.
        Assert.AreEqual(0, ArrowGuideLogic.ScreenDirectionIndex(new Vector2(Mathf.Cos(20f * Mathf.Deg2Rad), Mathf.Sin(20f * Mathf.Deg2Rad))));
        Assert.AreEqual(1, ArrowGuideLogic.ScreenDirectionIndex(new Vector2(Mathf.Cos(25f * Mathf.Deg2Rad), Mathf.Sin(25f * Mathf.Deg2Rad))));
        Assert.AreEqual(0, ArrowGuideLogic.ScreenDirectionIndex(new Vector2(Mathf.Cos(-20f * Mathf.Deg2Rad), Mathf.Sin(-20f * Mathf.Deg2Rad))));
        Assert.AreEqual(4, ArrowGuideLogic.ScreenDirectionIndex(new Vector2(-1f, -0.1f)));
        Assert.AreEqual(0, ArrowGuideLogic.ScreenDirectionIndex(Vector2.zero));
    }

    [Test]
    public void ArrowGuide_EdgePlacesDoNotFaceCamera()
    {
        Vector3 toCamera = Vector3.back * 4f;
        Assert.IsTrue(ArrowGuideLogic.FacesCamera(Vector3.back, toCamera, 65f));
        Assert.IsTrue(ArrowGuideLogic.FacesCamera(Quaternion.AngleAxis(60f, Vector3.up) * Vector3.back, toCamera, 65f));
        Assert.IsFalse(ArrowGuideLogic.FacesCamera(Quaternion.AngleAxis(70f, Vector3.up) * Vector3.back, toCamera, 65f));
        Assert.IsFalse(ArrowGuideLogic.FacesCamera(Vector3.forward, toCamera, 65f));
    }

    [Test]
    public void ArrowGuide_SnapsToCellCenter()
    {
        Assert.AreEqual(2f, ArrowGuideLogic.SnapToCellCenter(0.3f, 4f), 1e-5f);
        Assert.AreEqual(2f, ArrowGuideLogic.SnapToCellCenter(3.9f, 4f), 1e-5f);
        Assert.AreEqual(6f, ArrowGuideLogic.SnapToCellCenter(4.1f, 4f), 1e-5f);
    }

    [Test]
    public void ArrowGuide_EachDirectionPictureHasItsHeadOnItsSide()
    {
        // 그림마다 흰 몸의 무게중심이 그 방향 쪽으로 치우친다(머리가 넓고 꼬리가 가늘다).
        for (int d = 0; d < ArrowGuideLogic.DirectionCount; d++)
        {
            Vector2 sum = Vector2.zero;
            int count = 0;
            for (int y = 0; y < ArrowGuideLayer.ArrowCells; y++)
                for (int x = 0; x < ArrowGuideLayer.ArrowCells; x++)
                    if (ArrowGuideLayer.IsBody(d, x, y)) { sum += new Vector2(x - 6f, y - 6f); count++; }
            Assert.Greater(count, 30, "direction " + d);
            Assert.AreEqual(d, ArrowGuideLogic.ScreenDirectionIndex(sum / count), "direction " + d);
        }
    }

    [Test]
    public void ArrowGuide_InZoneFiltersInsideAndKeepsOutside()
    {
        Vector3 center = Vector3.back;
        Assert.IsTrue(ArrowGuideLogic.InZone(center, center, 20f));
        Assert.IsTrue(ArrowGuideLogic.InZone(Quaternion.AngleAxis(19f, Vector3.up) * center, center, 20f));
        Assert.IsFalse(ArrowGuideLogic.InZone(Quaternion.AngleAxis(21f, Vector3.up) * center, center, 20f));
        Assert.IsFalse(ArrowGuideLogic.InZone(-center, center, 20f));
        // 구역이 없으면(얼굴이 없는 씬) 어느 자리도 걸러지지 않는다.
        Assert.IsFalse(ArrowGuideLogic.InZone(center, Vector3.zero, 0f));
        Assert.IsFalse(ArrowGuideLogic.InZone(center, center, 0f));
    }

    [Test]
    public void ArrowGuide_FaceZoneCoversEveryFacePart()
    {
        foreach (float raise in new[] { 0f, 8.2f, BallFaceLogic.MaxRaiseDegrees })
        {
            BallFaceLogic.Zone(raise, out Vector3 center, out float radius);
            Assert.AreEqual(1f, center.magnitude, 1e-4f);
            Assert.Less(radius, 40f); // 앞면의 한쪽만 덮는다
            for (int i = 0; i < BallFaceLogic.PartCount; i++)
            {
                Vector3 part = BallFaceLogic.Local((BallFacePart)i, raise);
                // 부분마다 구역 안이고, 구역 가장자리에서 여유만큼 안쪽이다.
                Assert.IsTrue(ArrowGuideLogic.InZone(part, center, radius));
                Assert.LessOrEqual(Vector3.Angle(part, center), radius - BallFaceLogic.ZoneMarginDegrees + 0.01f);
            }
        }
    }

    [Test]
    public void ArrowGuide_FaceZoneKeepsArrowsAwayFromFaceOnly()
    {
        // 지금 꼬리(로컬 -z에서 아래로 11.3도)로 올린 얼굴의 구역.
        Vector3 tail = new Vector3(0f, -0.196f, -0.981f);
        BallFaceLogic.Zone(tail, out Vector3 center, out float radius);
        float raise = BallFaceLogic.RaiseDegrees(tail);
        Vector3 mouth = BallFaceLogic.Local(BallFacePart.Mouth, raise);
        Assert.IsTrue(ArrowGuideLogic.InZone(mouth, center, radius));
        // 피보나치 자리 80개 중 구역 안은 몇 개뿐이고, 공의 옆과 뒤는 그대로 남는다.
        int inside = 0;
        foreach (Vector3 p in ArrowGuideLogic.FibonacciPoints(80))
            if (ArrowGuideLogic.InZone(p, center, radius)) inside++;
        Assert.Greater(inside, 0);
        Assert.Less(inside, 8);
        Assert.IsFalse(ArrowGuideLogic.InZone(Vector3.right, center, radius));
        Assert.IsFalse(ArrowGuideLogic.InZone(Vector3.up, center, radius));
        Assert.IsFalse(ArrowGuideLogic.InZone(Vector3.forward, center, radius));
    }
}
