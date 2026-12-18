// BallFaceLogic(공 위 얼굴의 자리와 그림) EditMode 테스트. asmdef 없이 Editor 폴더의 기본 편집기 어셈블리에 둔다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class BallFaceLogicTests
{
    [Test]
    public void BallFace_WidthIsAboutHalfTheBallDiameter()
    {
        // 왼볼 바깥 끝에서 오른볼 바깥 끝까지가 화면에 보이는 공 지름의 0.4에서 0.6 사이다.
        float width = BallFaceLogic.FaceWidthPerDiameter();
        Assert.GreaterOrEqual(width, 0.4f);
        Assert.LessOrEqual(width, 0.6f);
    }

    [Test]
    public void BallFace_PiecesAreBigEnoughToRead()
    {
        // 화면 한 칸은 띄운 얼굴의 깊이에서 SilhouetteDiameterAtFace / 81이다. 눈은 가로 여섯 칸, 입은 가로 여덟 칸, 볼은 가로 다섯 칸을 넘는다.
        float screenCell = BallFaceLogic.SilhouetteDiameterAtFace / 81f;
        float texel = BallFaceLogic.TexelPerRadius;
        Assert.Greater(BallFaceLogic.Cells(BallFacePart.LeftEye).width * texel / screenCell, 6f);
        Assert.Greater(BallFaceLogic.Cells(BallFacePart.Mouth).width * texel / screenCell, 8f);
        Assert.Greater(BallFaceLogic.Cells(BallFacePart.LeftCheek).width * texel / screenCell, 5f);
        // 눈은 점이다: 한 눈의 가로가 공 지름의 8분의 1을 넘지 않는다.
        Assert.Less(BallFaceLogic.Cells(BallFacePart.LeftEye).width * texel / BallFaceLogic.SilhouetteDiameterAtFace, 0.125f);
    }

    [Test]
    public void BallFace_PiecesDoNotOverlap()
    {
        // 정면에서 본 조각들의 네모(월드, 공 반지름 1)가 서로 겹치지 않는다.
        var rects = new Rect[BallFaceLogic.PartCount];
        for (int i = 0; i < BallFaceLogic.PartCount; i++) rects[i] = FrontRect((BallFacePart)i);
        for (int a = 0; a < rects.Length; a++)
            for (int b = a + 1; b < rects.Length; b++)
                Assert.IsFalse(Overlaps(rects[a], rects[b]), (BallFacePart)a + " / " + (BallFacePart)b);
    }

    [Test]
    public void BallFace_ZoneCoversPieceCorners()
    {
        // 얼굴 구역이 부분의 가운데뿐 아니라 커진 그림의 네 모서리까지 덮는다.
        BallFaceLogic.Zone(0f, out Vector3 center, out float radius);
        for (int i = 0; i < BallFaceLogic.PartCount; i++)
        {
            var part = (BallFacePart)i;
            Rect r = FrontRect(part);
            float z = BallFaceLogic.BaseLocal(part).z * (1f + BallFaceLogic.Lift);
            foreach (Vector2 corner in new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax) })
                Assert.Less(Vector3.Angle(center, new Vector3(corner.x, corner.y, z)), radius, part.ToString());
        }
    }

    [Test]
    public void BallFace_TexelsDrawEyeMouthCheek()
    {
        // 조각마다 제 칸 안에 제 색이 있고, 조각 사이 줄은 비어 있다.
        RectInt eye = BallFaceLogic.Cells(BallFacePart.LeftEye);
        RectInt mouth = BallFaceLogic.Cells(BallFacePart.Mouth);
        RectInt cheek = BallFaceLogic.Cells(BallFacePart.LeftCheek);
        Assert.LessOrEqual(cheek.xMax, BallFaceLogic.AtlasWidth);
        Assert.LessOrEqual(eye.yMax, BallFaceLogic.AtlasHeight);
        Assert.Greater(Count(eye, 1), Count(eye, 2));
        Assert.Greater(Count(eye, 2), 0); // 눈 속 반짝이
        Assert.AreEqual(0, Count(eye, 3));
        Assert.Greater(Count(mouth, 1), 0);
        Assert.AreEqual(0, Count(mouth, 2) + Count(mouth, 3));
        Assert.Greater(Count(cheek, 3), 0);
        Assert.AreEqual(0, Count(cheek, 1) + Count(cheek, 2));
        for (int y = 0; y < BallFaceLogic.AtlasHeight; y++)
        {
            Assert.AreEqual(0, BallFaceLogic.Texel(eye.xMax, y));
            Assert.AreEqual(0, BallFaceLogic.Texel(mouth.xMax, y));
        }
        // 입은 양 끝이 가운데보다 높다(웃는 선).
        Assert.AreEqual(1, BallFaceLogic.Texel(mouth.xMin, mouth.yMax - 1));
        Assert.AreEqual(0, BallFaceLogic.Texel(mouth.xMin + mouth.width / 2, mouth.yMax - 1));
        Assert.AreEqual(1, BallFaceLogic.Texel(mouth.xMin + mouth.width / 2, mouth.yMin));
    }

    // 공을 여러 축으로 돌린 돌림들. 좌우, 위아래, 옆으로 기울이기, 그리고 섞은 것.
    static readonly Quaternion[] Spins =
    {
        Quaternion.identity,
        Quaternion.Euler(0f, 45f, 0f),
        Quaternion.Euler(0f, -90f, 0f),
        Quaternion.Euler(30f, 0f, 0f),
        Quaternion.Euler(0f, 0f, 60f),
        Quaternion.Euler(25f, -40f, 60f),
        Quaternion.Euler(-70f, 130f, -20f),
        Quaternion.AngleAxis(77f, new Vector3(1f, 2f, 3f).normalized),
    };

    static readonly Vector3 BallCenter = new Vector3(0.5f, -1f, 2f);
    const float BallRadius = 1.3f;

    static Vector3[] QuadOf(BallFacePart part, Quaternion spin)
    {
        var corners = new Vector3[4];
        BallFaceLogic.Quad(part, BallCenter, spin, BallRadius, 0f, corners);
        return corners;
    }

    static Vector3 Middle(Vector3[] corners) => (corners[0] + corners[1] + corners[2] + corners[3]) * 0.25f;

    [Test]
    public void BallFace_UnspunQuadsLieInTheFrontPlane()
    {
        // 돌리지 않은 공에서는 사각형의 가로가 +x, 세로가 +y다(정면 카메라의 오른쪽과 위쪽과 같다).
        for (int i = 0; i < BallFaceLogic.PartCount; i++)
        {
            var part = (BallFacePart)i;
            Vector3[] q = QuadOf(part, Quaternion.identity);
            RectInt cells = BallFaceLogic.Cells(part);
            float texel = BallRadius * BallFaceLogic.TexelPerRadius;
            Assert.Less(Vector3.Distance(q[3] - q[0], Vector3.right * (cells.width * texel)), 1e-4f, part.ToString());
            Assert.Less(Vector3.Distance(q[1] - q[0], Vector3.up * (cells.height * texel)), 1e-4f, part.ToString());
            Vector3 want = BallCenter + BallFaceLogic.BaseLocal(part) * (BallRadius * (1f + BallFaceLogic.Lift));
            Assert.Less(Vector3.Distance(Middle(q), want), 1e-4f, part.ToString());
        }
    }

    [Test]
    public void BallFace_EyeLineStaysParallelToMouth()
    {
        // 공을 어떻게 돌려도 두 눈을 잇는 줄과 입의 가로 방향이 나란하다. 모든 조각의 가로와 세로도 서로 나란하다.
        foreach (Quaternion spin in Spins)
        {
            string at = spin.eulerAngles.ToString();
            Vector3 eyeLine = (Middle(QuadOf(BallFacePart.RightEye, spin)) - Middle(QuadOf(BallFacePart.LeftEye, spin))).normalized;
            Vector3[] mouth = QuadOf(BallFacePart.Mouth, spin);
            Vector3 mouthAcross = (mouth[3] - mouth[0]).normalized;
            Assert.Less(Vector3.Angle(eyeLine, mouthAcross), 0.05f, at);
            Vector3 mouthUp = (mouth[1] - mouth[0]).normalized;
            for (int i = 0; i < BallFaceLogic.PartCount; i++)
            {
                Vector3[] q = QuadOf((BallFacePart)i, spin);
                Assert.Less(Vector3.Angle((q[3] - q[0]).normalized, mouthAcross), 0.05f, at);
                Assert.Less(Vector3.Angle((q[1] - q[0]).normalized, mouthUp), 0.05f, at);
            }
        }
    }

    [Test]
    public void BallFace_CheeksStayBelowAndOutsideTheEyes()
    {
        // 얼굴의 틀(오른쪽, 위쪽)로 재면 볼은 늘 제 쪽 눈의 아래 바깥에 있고, 그 어긋남은 돌리지 않았을 때와 같다.
        BallFaceLogic.Frame(Quaternion.identity, 0f, out Vector3 right0, out Vector3 up0, out _);
        Vector3 left0 = Middle(QuadOf(BallFacePart.LeftCheek, Quaternion.identity)) - Middle(QuadOf(BallFacePart.LeftEye, Quaternion.identity));
        Vector3 rightSide0 = Middle(QuadOf(BallFacePart.RightCheek, Quaternion.identity)) - Middle(QuadOf(BallFacePart.RightEye, Quaternion.identity));
        foreach (Quaternion spin in Spins)
        {
            BallFaceLogic.Frame(spin, 0f, out Vector3 right, out Vector3 up, out Vector3 front);
            Vector3 left = Middle(QuadOf(BallFacePart.LeftCheek, spin)) - Middle(QuadOf(BallFacePart.LeftEye, spin));
            Vector3 rightSide = Middle(QuadOf(BallFacePart.RightCheek, spin)) - Middle(QuadOf(BallFacePart.RightEye, spin));
            string at = spin.eulerAngles.ToString();
            Assert.Less(Vector3.Dot(left, up), 0f, at);       // 아래
            Assert.Less(Vector3.Dot(left, right), 0f, at);    // 왼볼은 왼눈의 왼쪽(바깥)
            Assert.Less(Vector3.Dot(rightSide, up), 0f, at);
            Assert.Greater(Vector3.Dot(rightSide, right), 0f, at); // 오른볼은 오른눈의 오른쪽(바깥)
            Assert.AreEqual(Vector3.Dot(left0, right0), Vector3.Dot(left, right), 1e-4f, at);
            Assert.AreEqual(Vector3.Dot(left0, up0), Vector3.Dot(left, up), 1e-4f, at);
            Assert.AreEqual(Vector3.Dot(rightSide0, right0), Vector3.Dot(rightSide, right), 1e-4f, at);
            Assert.AreEqual(Vector3.Dot(rightSide0, up0), Vector3.Dot(rightSide, up), 1e-4f, at);
            // 틀은 공의 돌림 그대로다.
            Assert.Less(Vector3.Distance(right, spin * Vector3.right), 1e-5f, at);
            Assert.Less(Vector3.Distance(up, spin * Vector3.up), 1e-5f, at);
            Assert.Less(Vector3.Distance(front, spin * Vector3.back), 1e-5f, at);
        }
    }

    [Test]
    public void BallFace_SparkleSitsInTheSameCornerOfBothEyes()
    {
        // 눈 속 흰 반짝이(그림 칸 1~2, 6~7)의 가운데가 눈 가운데에서 어긋난 방향이 두 눈에서 같고, 얼굴의 틀로는 늘 왼쪽 위다.
        RectInt eye = BallFaceLogic.Cells(BallFacePart.LeftEye);
        float su = (2f - eye.xMin) / eye.width, sv = (7f - eye.yMin) / eye.height; // 반짝이 2x2칸의 가운데
        Assert.AreEqual(2, BallFaceLogic.Texel(1, 6));
        Assert.AreEqual(2, BallFaceLogic.Texel(2, 7));
        foreach (Quaternion spin in Spins)
        {
            BallFaceLogic.Frame(spin, 0f, out Vector3 right, out Vector3 up, out _);
            Vector3[] l = QuadOf(BallFacePart.LeftEye, spin);
            Vector3[] r = QuadOf(BallFacePart.RightEye, spin);
            Vector3 lSparkle = l[0] + (l[3] - l[0]) * su + (l[1] - l[0]) * sv - Middle(l);
            Vector3 rSparkle = r[0] + (r[3] - r[0]) * su + (r[1] - r[0]) * sv - Middle(r);
            string at = spin.eulerAngles.ToString();
            Assert.Less(Vector3.Distance(lSparkle, rSparkle), 1e-4f, at);
            Assert.Less(Vector3.Dot(lSparkle, right), 0f, at);
            Assert.Greater(Vector3.Dot(lSparkle, up), 0f, at);
        }
    }

    [Test]
    public void BallFace_HidesAsOnePiece()
    {
        // 얼굴이 옆으로 가도 다섯 조각이 함께 보이고, 뒤로 가면 함께 안 보인다. 조각 하나만 먼저 사라지지 않는다.
        var spots = new BallFaceSpot[BallFaceLogic.PartCount];
        Vector3 camera = BallCenter + Vector3.back * 4.55f * BallRadius;
        for (int yaw = 0; yaw <= 180; yaw += 5)
        {
            string at = yaw.ToString();
            BallFaceLogic.Place(BallCenter, Quaternion.Euler(0f, yaw, 0f), BallRadius, BallFaceLogic.TailDirection, camera, Vector3.forward, false, spots);
            for (int i = 1; i < spots.Length; i++) Assert.AreEqual(spots[0].visible, spots[i].visible, at);
            if (yaw <= 45) Assert.IsTrue(spots[0].visible, at);
            if (yaw >= 100) Assert.IsFalse(spots[0].visible, at);
        }
    }

    static Rect FrontRect(BallFacePart part)
    {
        Vector3 c = BallFaceLogic.BaseLocal(part) * (1f + BallFaceLogic.Lift);
        RectInt cells = BallFaceLogic.Cells(part);
        float w = cells.width * BallFaceLogic.TexelPerRadius, h = cells.height * BallFaceLogic.TexelPerRadius;
        return new Rect(c.x - w * 0.5f, c.y - h * 0.5f, w, h);
    }

    static bool Overlaps(Rect a, Rect b)
    {
        const float eps = 1e-4f;
        return a.xMin < b.xMax - eps && b.xMin < a.xMax - eps && a.yMin < b.yMax - eps && b.yMin < a.yMax - eps;
    }

    static int Count(RectInt cells, int kind)
    {
        int n = 0;
        for (int y = cells.yMin; y < cells.yMax; y++)
            for (int x = cells.xMin; x < cells.xMax; x++)
                if (BallFaceLogic.Texel(x, y) == kind) n++;
        return n;
    }
}
