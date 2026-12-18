// 화면에 보이는 숫자('꼬리 N%')와 정리 끝 판정이 한 값인지 확인한다: 숫자(HairyBallGoal.ShownPercent)가 100이 되는 그때가 정리 끝이고,
// 100이 보이는데 정리 끝이 아닌 값도, 정리 끝인데 100이 아닌 값도 없다.
using BeforeJam.HairyBall;
using NUnit.Framework;

public class HundredIsClearTests
{
    const float ClearAt = HairyBallGoal.DefaultClearAt;

    // 판정이 내는 대로 글을 만든다(게임에서 글이 받는 것과 같다).
    static string TextAt(float visible) => ZeroHud.FormatGoal(visible, HairyBallGoal.IsClearAt(visible));

    [Test]
    public void Shown99_IsNotClear_Shown100_IsClear()
    {
        Assert.AreEqual(99, HairyBallGoal.ShownPercent(0.99f));
        Assert.IsFalse(HairyBallGoal.IsClearAt(0.99f));
        Assert.AreEqual("꼬리 99%", TextAt(0.99f));

        Assert.AreEqual(100, HairyBallGoal.ShownPercent(1f));
        Assert.IsTrue(HairyBallGoal.IsClearAt(1f));
        Assert.AreEqual("꼬리 100%\n정리 끝", TextAt(1f));
    }

    [Test]
    public void AroundTheEdge_NumberAndClearAgree()
    {
        // 100이 되기 바로 앞, 바로 그 언저리, 그 뒤.
        float[] before = { 0f, 0.5f, 0.98f, 0.99f, 0.994f, 0.9949f };
        float[] after = { 0.9951f, 0.996f, 0.999f, 1f, 1.2f };
        foreach (float visible in before)
        {
            Assert.Less(HairyBallGoal.ShownPercent(visible), 100, "visible " + visible);
            Assert.IsFalse(HairyBallGoal.IsClearAt(visible), "visible " + visible);
        }
        foreach (float visible in after)
        {
            Assert.AreEqual(100, HairyBallGoal.ShownPercent(visible), "visible " + visible);
            Assert.IsTrue(HairyBallGoal.IsClearAt(visible), "visible " + visible);
        }
    }

    [Test]
    public void Sweep_NoValueWhereNumberAndClearDisagree()
    {
        // 보이는 진행률 0.98에서 1.0까지 촘촘히(0.00001씩) 훑는다: 숫자는 내려가지 않고, 100인 때와 정리 끝인 때가 늘 같고, 글도 같은 숫자를 쓴다.
        int last = 0;
        bool sawNotClear = false, sawClear = false;
        for (int i = 0; i <= 2000; i++)
        {
            float visible = 0.98f + i * 0.00001f;
            int shown = HairyBallGoal.ShownPercent(visible);
            bool clear = HairyBallGoal.IsClearAt(visible);
            Assert.GreaterOrEqual(shown, last, "visible " + visible);
            Assert.AreEqual(shown == 100, clear, "visible " + visible + " shown " + shown);
            Assert.AreEqual(clear ? "꼬리 100%\n정리 끝" : "꼬리 " + shown + "%", TextAt(visible), "visible " + visible);
            last = shown;
            if (clear) sawClear = true;
            else sawNotClear = true;
        }
        Assert.IsTrue(sawNotClear);
        Assert.IsTrue(sawClear);
        Assert.AreEqual(100, last);
    }

    [Test]
    public void RawSweep_ThroughVisibleAchievement_Agrees()
    {
        // 날것 진행률에서 시작해도 같다: 기본 clearAt 0.9에서 날것 0.895는 99%이고 정리 끝이 아니며, 0.896부터는 100%이고 정리 끝이다.
        float low = HairyBallGoal.VisibleAchievement(0.895f, ClearAt);
        Assert.AreEqual(99, HairyBallGoal.ShownPercent(low));
        Assert.IsFalse(HairyBallGoal.IsClearAt(low));
        float high = HairyBallGoal.VisibleAchievement(0.896f, ClearAt);
        Assert.AreEqual(100, HairyBallGoal.ShownPercent(high));
        Assert.IsTrue(HairyBallGoal.IsClearAt(high));

        for (int i = 0; i <= 2000; i++)
        {
            float raw = 0.88f + i * 0.00001f;
            float visible = HairyBallGoal.VisibleAchievement(raw, ClearAt);
            Assert.AreEqual(HairyBallGoal.ShownPercent(visible) == 100, HairyBallGoal.IsClearAt(visible), "raw " + raw);
        }
        Assert.IsTrue(HairyBallGoal.IsClearAt(HairyBallGoal.VisibleAchievement(0.9f, ClearAt)));
        Assert.IsTrue(HairyBallGoal.IsClearAt(HairyBallGoal.VisibleAchievement(1f, ClearAt)));
    }
}
