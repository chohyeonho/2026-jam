// 꼬리 빛(TailGlow)의 셈 확인: 나온 순간의 반짝임, 숨쉬기, 마우스 올림. 편집기 화면 없이 돈다.
// 부르는 줄: unity-test <worktree> EditMode TailGlowTests TestName
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class TailGlowTests
{
    const float Flash = 0.4f, FlashBands = 0.5f, Period = 1.6f, BreathBands = 0.18f, HoverBands = 0.14f;

    static float Glow(float flashElapsed, float breathElapsed, bool breathing, bool hovering) =>
        TailGlow.GlowBands(flashElapsed, breathElapsed, breathing, hovering, Flash, FlashBands, Period, BreathBands, HoverBands);

    [Test]
    public void TailGlow_FlashRisesOnceAndEnds()
    {
        Assert.AreEqual(0f, TailGlow.FlashScale(0f, Flash), 1e-4f);
        Assert.AreEqual(1f, TailGlow.FlashScale(Flash * 0.5f, Flash), 1e-4f);
        Assert.AreEqual(0f, TailGlow.FlashScale(Flash, Flash), 1e-4f);
        Assert.AreEqual(0f, TailGlow.FlashScale(-1f, Flash), 1e-4f);
        Assert.AreEqual(0f, TailGlow.FlashScale(Flash * 2f, Flash), 1e-4f);
    }

    [Test]
    public void TailGlow_BreathStartsDarkAndPeaksAtHalfPeriod()
    {
        Assert.AreEqual(0f, TailGlow.Breath(0f, Period), 1e-4f);
        Assert.AreEqual(1f, TailGlow.Breath(Period * 0.5f, Period), 1e-4f);
        Assert.AreEqual(0f, TailGlow.Breath(Period, Period), 1e-4f);
    }

    [Test]
    public void TailGlow_BreathNeverFasterThanThreeTimesASecond()
    {
        // 주기를 0.05초로 두어도 1/3초 주기로 돈다: 1/6초에 가장 밝다.
        Assert.AreEqual(1f, TailGlow.Breath(1f / 6f, 0.05f), 1e-3f);
        Assert.AreEqual(0f, TailGlow.Breath(1f / 3f, 0.05f), 1e-3f);
    }

    [Test]
    public void TailGlow_HoverAddsOneStepOnlyWhileBreathing()
    {
        float t = 2f; // 반짝임이 끝난 뒤
        float breath = Glow(t, Period * 0.25f, true, false);
        float hover = Glow(t, Period * 0.25f, true, true);
        Assert.AreEqual(BreathBands * 0.5f, breath, 1e-4f);
        Assert.AreEqual(breath + HoverBands, hover, 1e-4f);
        // 잡고 있거나 돌아가는 중(숨쉬지 않음)에는 올려도 밝아지지 않는다.
        Assert.AreEqual(0f, Glow(t, Period * 0.25f, false, true), 1e-4f);
    }

    [Test]
    public void TailGlow_FlashIsBrighterThanBreathAndHover()
    {
        float peak = Glow(Flash * 0.5f, Flash * 0.5f, true, true);
        Assert.AreEqual(FlashBands, peak, 1e-4f);
        Assert.Greater(FlashBands, BreathBands + HoverBands);
    }

    [Test]
    public void TailGlow_RimPulsesBetweenMinAndMaxAndHoverAdds()
    {
        Assert.AreEqual(0.2f, TailGlow.RimShare(0f, true, false, 0.2f, 0.55f, 0.15f), 1e-4f);
        Assert.AreEqual(0.55f, TailGlow.RimShare(1f, true, false, 0.2f, 0.55f, 0.15f), 1e-4f);
        Assert.AreEqual(0.7f, TailGlow.RimShare(1f, true, true, 0.2f, 0.55f, 0.15f), 1e-4f);
        // 잡고 있거나 돌아가는 중에는 맥박도 올림도 없이 가장 얇다.
        Assert.AreEqual(0.2f, TailGlow.RimShare(1f, false, true, 0.2f, 0.55f, 0.15f), 1e-4f);
    }

    [Test]
    public void TailGlow_TwinkleStarsTakeTurns()
    {
        const float p = 0.9f;
        // 첫 별은 반 주기에 가장 크고, 그때 셋째 별은 아직 차례가 아니다.
        Assert.AreEqual(1f, TailGlow.Twinkle(p * 0.5f, 0, 6, p), 1e-4f);
        Assert.AreEqual(0f, TailGlow.Twinkle(p * 0.5f, 2, 6, p), 1e-4f);
        // 둘째 별은 반 주기 늦게 시작한다.
        Assert.AreEqual(1f, TailGlow.Twinkle(p, 1, 6, p), 1e-4f);
        Assert.AreEqual(0f, TailGlow.Twinkle(1f, 0, 0, p), 1e-4f);
    }

    [Test]
    public void TailGlow_DefaultPulseIsAboutOneSecond()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        try
        {
            Assert.AreEqual(1f, settings.tailGlowPulseSeconds, 1e-4f);
            Assert.GreaterOrEqual(settings.tailGlowTwinkleSeconds, 1f / TailGlow.MaxBlinksPerSecond);
            Assert.Less(settings.tailGlowRimMin, settings.tailGlowRimMax);
        }
        finally
        {
            Object.DestroyImmediate(settings);
        }
    }

    [Test]
    public void TailGlow_DefaultSettingsKeepBlinksAtMostThreeASecond()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        try
        {
            Assert.IsTrue(settings.tailGlowEnabled);
            Assert.GreaterOrEqual(settings.tailGlowFlashSeconds, 1f / TailGlow.MaxBlinksPerSecond);
            Assert.GreaterOrEqual(settings.tailGlowBreathSeconds, 1f / TailGlow.MaxBlinksPerSecond);
            Assert.Greater(settings.tailGlowFlashBands, settings.tailGlowBreathBands + settings.tailGlowHoverBands);
        }
        finally
        {
            Object.DestroyImmediate(settings);
        }
    }
}
