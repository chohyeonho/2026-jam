// 화면 글에는 달성도 줄("꼬리 P%", 끝나면 "정리 끝")만 있고,
// 수학 값 줄("영점 N개, 지수 합 +S")은 어떤 경우에도 없는지 확인한다.
using BeforeJam.HairyBall;
using NUnit.Framework;

public class ZeroHudMathLineTests
{
    static void AssertNoMathWords(string text)
    {
        StringAssert.DoesNotContain("영점", text);
        StringAssert.DoesNotContain("지수", text);
    }

    [Test]
    public void Goal_TextIsGoalLineOnly()
    {
        string text = ZeroHud.Compose(true, 0.5f, false);
        Assert.AreEqual(ZeroHud.FormatGoal(0.5f, false), text);
        AssertNoMathWords(text);
    }

    [Test]
    public void Cleared_TextIsGoalLineOnly()
    {
        string text = ZeroHud.Compose(true, 1f, true);
        Assert.AreEqual(ZeroHud.FormatGoal(1f, true), text);
        AssertNoMathWords(text);
    }

    [Test]
    public void NoGoal_TextIsEmpty()
    {
        Assert.AreEqual("", ZeroHud.Compose(false, 0f, false));
    }

    [Test]
    public void GoalLine_HasNoMathWords_AtAnyProgress()
    {
        for (int i = 0; i <= 10; i++)
        {
            AssertNoMathWords(ZeroHud.FormatGoal(i / 10f, false));
            AssertNoMathWords(ZeroHud.FormatGoal(i / 10f, true));
        }
    }
}
