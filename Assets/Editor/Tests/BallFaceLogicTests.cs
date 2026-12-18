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
