// 고양이 커지기 배율(CatGrowLogic)의 EditMode 시험.
using BeforeJam.HairyBall;
using NUnit.Framework;

public class CatGrowLogicTests
{
    const float Full = 1.58f;
    const float Steep = 6f;

    [Test]
    public void Scale_IsOneAtZero_AndFullAtOne()
    {
        Assert.AreEqual(1f, CatGrowLogic.Scale(0f, true, Full, Steep), 1e-5f);
        Assert.AreEqual(Full, CatGrowLogic.Scale(1f, true, Full, Steep), 1e-5f);
        Assert.AreEqual(Full, CatGrowLogic.Scale(2f, true, Full, Steep), 1e-5f);
        Assert.AreEqual(1f, CatGrowLogic.Scale(-1f, true, Full, Steep), 1e-5f);
    }

    [Test]
    public void Scale_NeverDrops_AsProgressRises()
    {
        float last = CatGrowLogic.Scale(0f, true, Full, Steep);
        for (int i = 1; i <= 100; i++)
        {
            float now = CatGrowLogic.Scale(i / 100f, true, Full, Steep);
            Assert.GreaterOrEqual(now, last);
            last = now;
        }
    }

    [Test]
    public void Scale_HardlyGrowsInFirstHalf_AndGrowsMostNearTheEnd()
    {
        float half = CatGrowLogic.Scale(0.5f, true, Full, Steep);
        float ninety = CatGrowLogic.Scale(0.9f, true, Full, Steep);
        // 앞쪽 절반에서는 커질 몫의 10%도 안 커진다.
        Assert.Less(half - 1f, (Full - 1f) * 0.1f);
        // 90%에서는 절반 넘게 커졌고, 남은 10% 구간이 앞쪽 절반보다 많이 키운다.
        Assert.Greater(ninety - 1f, (Full - 1f) * 0.5f);
        Assert.Greater(Full - ninety, half - 1f);
    }

    [Test]
    public void Scale_IsOne_WhenOff()
    {
        Assert.AreEqual(1f, CatGrowLogic.Scale(0f, false, Full, Steep), 1e-6f);
        Assert.AreEqual(1f, CatGrowLogic.Scale(1f, false, Full, Steep), 1e-6f);
    }

    [Test]
    public void Distance_DividesByScale()
    {
        Assert.AreEqual(4.55f, CatGrowLogic.Distance(4.55f, 1f), 1e-5f);
        Assert.AreEqual(4.55f / Full, CatGrowLogic.Distance(4.55f, Full), 1e-5f);
    }
}
