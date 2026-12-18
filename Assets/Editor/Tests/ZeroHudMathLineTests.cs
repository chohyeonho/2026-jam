// 화면 글에서 수학 값 줄("영점 N개, 지수 합 +S")은 설정 showMathHud가 켜졌을 때만 나오고,
// 플레이어용 달성도 줄은 늘 나오는지 확인한다. 설정의 기본값은 끔이다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class ZeroHudMathLineTests
{
    [Test]
    public void Settings_ShowMathHud_DefaultsToOff()
    {
        HairyBallSettings settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        try
        {
            Assert.IsFalse(settings.showMathHud);
        }
        finally
        {
            Object.DestroyImmediate(settings);
        }
    }

    [Test]
    public void Off_HasNoMathLine_OnlyGoalLine()
    {
        string text = ZeroHud.Compose(false, 2, 2, true, 0.5f, false);
        StringAssert.DoesNotContain(ZeroHud.Format(2, 2), text);
        Assert.AreEqual(ZeroHud.FormatGoal(0.5f, false), text);
    }

    [Test]
    public void On_HasMathLineAboveGoalLine()
    {
        string text = ZeroHud.Compose(true, 2, 2, true, 0.5f, false);
        Assert.AreEqual(ZeroHud.Format(2, 2) + "\n" + ZeroHud.FormatGoal(0.5f, false), text);
    }

    [Test]
    public void GoalLine_IsThereEitherWay_ClearedToo()
    {
        string goalLine = ZeroHud.FormatGoal(1f, true);
        StringAssert.Contains(goalLine, ZeroHud.Compose(false, 4, 2, true, 1f, true));
        StringAssert.Contains(goalLine, ZeroHud.Compose(true, 4, 2, true, 1f, true));
    }

    [Test]
    public void NoGoal_OffIsEmpty_OnIsMathLineOnly()
    {
        Assert.AreEqual("", ZeroHud.Compose(false, 2, 2, false, 0f, false));
        Assert.AreEqual(ZeroHud.Format(2, 2), ZeroHud.Compose(true, 2, 2, false, 0f, false));
    }
}
