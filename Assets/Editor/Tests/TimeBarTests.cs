// 'TIME' 막대(PlayerHealthLogic.BarTier, SecondsShown, FillAmount)를 확인한다:
// 50% 이상 초록, 50% 아래 노랑, 20% 아래 빨강, 숫자는 남은 초를 올려 센 정수(60 ... 0), 채움은 홈 안에서 남은 몫만큼이다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class TimeBarTests
{
    [Test]
    public void Tier_GreenYellowRed_ByRemainingShare()
    {
        Assert.AreEqual(0, PlayerHealthLogic.BarTier(1f, 0.5f, 0.2f));
        Assert.AreEqual(0, PlayerHealthLogic.BarTier(0.5f, 0.5f, 0.2f));
        Assert.AreEqual(1, PlayerHealthLogic.BarTier(0.49f, 0.5f, 0.2f));
        Assert.AreEqual(1, PlayerHealthLogic.BarTier(0.2f, 0.5f, 0.2f));
        Assert.AreEqual(2, PlayerHealthLogic.BarTier(0.19f, 0.5f, 0.2f));
        Assert.AreEqual(2, PlayerHealthLogic.BarTier(0f, 0.5f, 0.2f));
    }

    [Test]
    public void Seconds_CountDownFromSixtyToZero()
    {
        Assert.AreEqual(60, PlayerHealthLogic.SecondsShown(60f));
        Assert.AreEqual(60, PlayerHealthLogic.SecondsShown(59.5f));
        Assert.AreEqual(59, PlayerHealthLogic.SecondsShown(59f));
        Assert.AreEqual(1, PlayerHealthLogic.SecondsShown(0.2f));
        Assert.AreEqual(0, PlayerHealthLogic.SecondsShown(0f));
    }

    [Test]
    public void Fill_EmptyAtZero_FullAtOne_InsideTheGroove()
    {
        Assert.AreEqual(0f, PlayerHealthLogic.FillAmount(0f, 0.19f, 0.97f));
        Assert.AreEqual(0.97f, PlayerHealthLogic.FillAmount(1f, 0.19f, 0.97f), 1e-5f);
        Assert.AreEqual(0.58f, PlayerHealthLogic.FillAmount(0.5f, 0.19f, 0.97f), 1e-5f);
    }

    [Test]
    public void Bar_HoldsAtSixty_BeforeTheFirstComb_AndStopsWhenCleared()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        var host = new GameObject("TimeBarTestHost");
        try
        {
            PlayerHealth player = PlayerHealth.Attach(host, settings, null, null, null);
            player.Step(5f, false, false);
            Assert.AreEqual(60, player.SecondsShown);
            Assert.AreEqual(settings.timeBarGreen, player.BarColor);
            player.Step(35f, true, false);
            Assert.AreEqual(25, player.SecondsShown);
            Assert.AreEqual(settings.timeBarYellow, player.BarColor);
            player.Step(14f, true, false); // 11초 남음: 빨강이고, 경고(10초 이하)에는 아직 들지 않는다.
            Assert.AreEqual(11, player.SecondsShown);
            Assert.AreEqual(settings.timeBarRed, player.BarColor);
            player.Step(5f, true, true);
            Assert.AreEqual(11, player.SecondsShown);
        }
        finally
        {
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(settings);
        }
    }
}
