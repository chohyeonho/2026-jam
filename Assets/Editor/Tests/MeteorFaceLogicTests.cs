// 별똥별이 닿을 때의 놀란 표정: 상태의 셈(MeteorFaceLogic)과 더한 그림 칸(BallCatFaceLogic)의 확인.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class MeteorFaceLogicTests
{
    [Test]
    public void HitStartsTheFullTime()
    {
        float remaining = MeteorFaceLogic.Step(0f, 0.016f, 3, 4, 0.5f);
        Assert.AreEqual(0.5f, remaining, 1e-6f);
        Assert.IsTrue(MeteorFaceLogic.IsStartled(remaining));
    }

    [Test]
    public void TimeRunsDownAndComesBackToNormal()
    {
        float remaining = MeteorFaceLogic.Step(0f, 0f, 0, 1, 0.5f);
        remaining = MeteorFaceLogic.Step(remaining, 0.15f, 1, 1, 0.5f);
        Assert.AreEqual(0.35f, remaining, 1e-5f);
        Assert.AreEqual(MeteorFaceLogic.Squeeze, MeteorFaceLogic.Look(remaining, 1));
        remaining = MeteorFaceLogic.Step(remaining, 0.85f, 1, 1, 0.5f);
        Assert.AreEqual(0f, remaining, 1e-6f);
        Assert.IsFalse(MeteorFaceLogic.IsStartled(remaining));
        Assert.AreEqual(MeteorFaceLogic.Normal, MeteorFaceLogic.Look(remaining, 1));
        Assert.AreEqual(MeteorFaceLogic.Normal, MeteorFaceLogic.Look(remaining, 2));
    }

    [Test]
    public void SecondHitStartsOver()
    {
        float remaining = MeteorFaceLogic.Step(0.1f, 0.016f, 1, 2, 0.5f);
        Assert.AreEqual(0.5f, remaining, 1e-6f);
    }

    [Test]
    public void NoHitNeverStartles()
    {
        Assert.AreEqual(0f, MeteorFaceLogic.Step(0f, 0.016f, 2, 2, 0.5f), 1e-6f);
        Assert.AreEqual(0f, MeteorFaceLogic.Step(0f, 0.016f, 2, 0, 0.5f), 1e-6f); // 수가 줄어든 것(새 판)은 닿은 것이 아니다
        Assert.AreEqual(0f, MeteorFaceLogic.Step(0f, 0.016f, 0, 1, -1f), 1e-6f);  // 시간이 0 아래면 놀라지 않는다
    }

    [Test]
    public void StyleChoosesTheLook()
    {
        Assert.AreEqual(MeteorFaceLogic.Squeeze, MeteorFaceLogic.Look(0.3f, 1));
        Assert.AreEqual(MeteorFaceLogic.Round, MeteorFaceLogic.Look(0.3f, 2));
        Assert.AreEqual(MeteorFaceLogic.Squeeze, MeteorFaceLogic.Look(0.3f, 0)); // 모르는 값은 꼴 1
    }

    static int Count(RectInt cells, int kind)
    {
        int n = 0;
        for (int y = cells.yMin; y < cells.yMax; y++)
            for (int x = cells.xMin; x < cells.xMax; x++)
                if (BallCatFaceLogic.Texel(x, y) == kind) n++;
        return n;
    }

    [Test]
    public void StartledCellsLieInsideTheAtlasAndAreDrawn()
    {
        RectInt[] all = { BallCatFaceLogic.SqueezeEyeCells, BallCatFaceLogic.RoundEyeCells, BallCatFaceLogic.MouthCells };
        foreach (RectInt cells in all)
        {
            Assert.GreaterOrEqual(cells.xMin, 0);
            Assert.LessOrEqual(cells.xMax, BallCatFaceLogic.AtlasWidth);
            Assert.LessOrEqual(cells.yMax, BallCatFaceLogic.AtlasHeight);
            Assert.Greater(Count(cells, 1), 0);
        }
        // 꼭 감은 눈에는 흰 반짝임이 없고, 동그란 눈에는 작은 흰 반짝임이 있다.
        Assert.AreEqual(0, Count(BallCatFaceLogic.SqueezeEyeCells, 2));
        Assert.AreEqual(4, Count(BallCatFaceLogic.RoundEyeCells, 2));
        // 동그란 눈은 평소 눈(4x7)보다 크다.
        Assert.Greater(Count(BallCatFaceLogic.RoundEyeCells, 1) + 4, Count(BallCatFaceLogic.Cells(0), 1));
        // 평소 눈과 볼의 칸은 그대로다.
        Assert.AreEqual(new RectInt(0, 0, 4, 7), BallCatFaceLogic.Cells(0));
        Assert.AreEqual(new RectInt(0, 9, 5, 4), BallCatFaceLogic.Cells(BallCatFaceLogic.LeftCheek));
    }

    [Test]
    public void SqueezeEyePointsToTheRight()
    {
        // '>' 꼴: 가운데 줄의 어두운 칸이 위아래 끝 줄의 어두운 칸보다 오른쪽이다. 오른눈은 그릴 때 좌우를 뒤집어 '<'가 된다.
        RectInt c = BallCatFaceLogic.SqueezeEyeCells;
        int mid = c.yMin + c.height / 2;
        Assert.AreEqual(1, BallCatFaceLogic.Texel(c.xMax - 1, mid));
        Assert.AreEqual(0, BallCatFaceLogic.Texel(c.xMax - 1, c.yMin));
        Assert.AreEqual(1, BallCatFaceLogic.Texel(c.xMin, c.yMin));
        Assert.AreEqual(1, BallCatFaceLogic.Texel(c.xMin, c.yMax - 1));
    }
}
