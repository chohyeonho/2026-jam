// 빗는 동안의 나른한 표정 셈(CombFaceLogic)의 시험.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class CombFaceLogicTests
{
    const float Hold = 0.3f;

    [Test]
    public void 한_번도_빗지_않았으면_평소_눈이다()
    {
        Assert.AreEqual(CombFaceLogic.Normal, CombFaceLogic.Look(false, CombFaceLogic.NotYet, Hold, false));
        float since = CombFaceLogic.Step(CombFaceLogic.NotYet, 0.016f, false);
        Assert.AreEqual(CombFaceLogic.Normal, CombFaceLogic.Look(false, since, Hold, false));
    }

    [Test]
    public void 빗는_동안은_나른한_눈이다()
    {
        float since = CombFaceLogic.Step(CombFaceLogic.NotYet, 0.016f, true);
        Assert.AreEqual(0f, since);
        Assert.AreEqual(CombFaceLogic.Drowsy, CombFaceLogic.Look(true, since, Hold, false));
        // 머무는 시간이 0이어도 빗는 동안은 나른하다
        Assert.AreEqual(CombFaceLogic.Drowsy, CombFaceLogic.Look(true, since, 0f, false));
    }

    [Test]
    public void 멈춘_뒤_머무는_시간_안에는_나른하고_지나면_평소로_돌아온다()
    {
        float since = CombFaceLogic.Step(5f, 0.016f, true);
        since = CombFaceLogic.Step(since, 0.1f, false);
        Assert.AreEqual(0.1f, since, 1e-6f);
        Assert.AreEqual(CombFaceLogic.Drowsy, CombFaceLogic.Look(false, since, Hold, false));
        since = CombFaceLogic.Step(since, 0.1f, false);
        Assert.AreEqual(CombFaceLogic.Drowsy, CombFaceLogic.Look(false, since, Hold, false));
        since = CombFaceLogic.Step(since, 0.15f, false);
        Assert.AreEqual(CombFaceLogic.Normal, CombFaceLogic.Look(false, since, Hold, false));
        // 1초 뒤에도 평소다
        since = CombFaceLogic.Step(since, 0.65f, false);
        Assert.AreEqual(CombFaceLogic.Normal, CombFaceLogic.Look(false, since, Hold, false));
    }

    [Test]
    public void 머무는_시간이_0이면_멈추자마자_평소다()
    {
        float since = CombFaceLogic.Step(0f, 0.016f, false);
        Assert.AreEqual(CombFaceLogic.Normal, CombFaceLogic.Look(false, since, 0f, false));
    }

    [Test]
    public void 다시_빗으면_지난_시간이_0으로_돌아간다()
    {
        float since = CombFaceLogic.Step(0f, 0.2f, false);
        since = CombFaceLogic.Step(since, 0.016f, true);
        Assert.AreEqual(0f, since);
        Assert.IsTrue(CombFaceLogic.IsDrowsy(true, since, Hold));
    }

    [Test]
    public void 음수_시간은_더하지_않는다()
    {
        Assert.AreEqual(0.1f, CombFaceLogic.Step(0.1f, -1f, false), 1e-6f);
    }

    [Test]
    public void 놀란_표정과_겹치면_나른한_눈을_그리지_않는다()
    {
        Assert.AreEqual(CombFaceLogic.Normal, CombFaceLogic.Look(true, 0f, Hold, true));
        Assert.AreEqual(CombFaceLogic.Normal, CombFaceLogic.Look(false, 0.1f, Hold, true));
        Assert.AreEqual(CombFaceLogic.Drowsy, CombFaceLogic.Look(true, 0f, Hold, false));
    }

    [Test]
    public void 나른한_눈은_좌우가_같고_아래로_굽은_선이다()
    {
        RectInt cells = CombFaceLogic.DrowsyEyeCells;
        int dark = 0;
        for (int y = 0; y < cells.height; y++)
        {
            for (int x = 0; x < cells.width; x++)
            {
                Assert.AreEqual(CombFaceLogic.DrowsyTexel(x, y), CombFaceLogic.DrowsyTexel(cells.width - 1 - x, y));
                dark += CombFaceLogic.DrowsyTexel(x, y);
            }
        }
        Assert.AreEqual(16, dark);
        // 양 끝이 올라가고 가운데는 아래에 있다
        Assert.AreEqual(1, CombFaceLogic.DrowsyTexel(0, 2));
        Assert.AreEqual(0, CombFaceLogic.DrowsyTexel(3, 2));
        Assert.AreEqual(1, CombFaceLogic.DrowsyTexel(3, 0));
        Assert.AreEqual(0, CombFaceLogic.DrowsyTexel(0, 0));
        Assert.AreEqual(0, CombFaceLogic.DrowsyTexel(7, 1));
    }

    [Test]
    public void 나른한_눈_칸은_그림_안이고_평소_조각과_겹치지_않는다()
    {
        RectInt cells = CombFaceLogic.DrowsyEyeCells;
        Assert.GreaterOrEqual(cells.xMin, 0);
        Assert.GreaterOrEqual(cells.yMin, 0);
        Assert.LessOrEqual(cells.xMax, BallCatFaceLogic.AtlasWidth);
        Assert.LessOrEqual(cells.yMax, BallCatFaceLogic.AtlasHeight);
        for (int part = 0; part < BallCatFaceLogic.PartCount; part++)
            Assert.IsFalse(cells.Overlaps(BallCatFaceLogic.Cells(part)), "part " + part);
        // 그림이 그 칸에 나른한 눈을 그린다
        for (int y = 0; y < cells.height; y++)
            for (int x = 0; x < cells.width; x++)
                Assert.AreEqual(CombFaceLogic.DrowsyTexel(x, y), BallCatFaceLogic.Texel(cells.x + x, cells.y + y));
        // 평소 눈과 볼, 코는 그대로다
        Assert.AreEqual(1, BallCatFaceLogic.Texel(1, 3));
        Assert.AreEqual(0, BallCatFaceLogic.Texel(0, 0));
        Assert.AreEqual(3, BallCatFaceLogic.Texel(2, 10));
        Assert.AreEqual(1, BallCatFaceLogic.Texel(5, 0));
        Assert.AreEqual(0, BallCatFaceLogic.Texel(2, 13));
    }
}
