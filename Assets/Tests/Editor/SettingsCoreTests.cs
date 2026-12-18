using System;
using BeforeJam.Core;
using NUnit.Framework;
using UnityEngine;

public class SettingsCoreTests
{
    [Test]
    public void PercentToGain_MapsZeroHundredTwoHundred()
    {
        Assert.AreEqual(0f, GameSettings.PercentToGain(0), 1e-6f);
        Assert.AreEqual(1f, GameSettings.PercentToGain(100), 1e-6f);
        Assert.AreEqual(2f, GameSettings.PercentToGain(200), 1e-6f);
        Assert.AreEqual(0.5f, GameSettings.PercentToGain(50), 1e-6f);
    }

    [Test]
    public void PercentToGain_ClampsOutsideRange()
    {
        Assert.AreEqual(0f, GameSettings.PercentToGain(-10), 1e-6f);
        Assert.AreEqual(2f, GameSettings.PercentToGain(300), 1e-6f);
    }

    [Test]
    public void PercentToDb_HundredIsZero_TwoHundredIsSixDb_ZeroIsSilent()
    {
        Assert.AreEqual(0f, GameSettings.PercentToDb(100), 1e-4f);
        Assert.AreEqual(6.0206f, GameSettings.PercentToDb(200), 1e-3f);
        Assert.AreEqual(-80f, GameSettings.PercentToDb(0), 1e-6f);
        Assert.AreEqual(-6.0206f, GameSettings.PercentToDb(50), 1e-3f);
    }

    [Test]
    public void CombinedGain_MultipliesMasterAndGroup()
    {
        Assert.AreEqual(1f, GameSettings.CombinedGain(100, 100), 1e-6f);
        Assert.AreEqual(4f, GameSettings.CombinedGain(200, 200), 1e-6f);
        Assert.AreEqual(0f, GameSettings.CombinedGain(0, 200), 1e-6f);
        Assert.AreEqual(0f, GameSettings.CombinedGain(200, 0), 1e-6f);
    }

    [Test]
    public void Scale_DoublesSamplesAndClips()
    {
        var data = new[] { 0.25f, -0.25f, 0.75f, -0.75f };
        VolumeBoost.Scale(data, 2f);
        Assert.AreEqual(0.5f, data[0], 1e-6f);
        Assert.AreEqual(-0.5f, data[1], 1e-6f);
        Assert.AreEqual(1f, data[2], 1e-6f);
        Assert.AreEqual(-1f, data[3], 1e-6f);
    }

    [Test]
    public void Scale_GainOneLeavesSamples_GainZeroSilences()
    {
        var same = new[] { 0.3f, -0.9f };
        VolumeBoost.Scale(same, 1f);
        Assert.AreEqual(0.3f, same[0]);
        Assert.AreEqual(-0.9f, same[1]);

        var silent = new[] { 0.3f, -0.9f };
        VolumeBoost.Scale(silent, 0f);
        Assert.AreEqual(0f, silent[0]);
        Assert.AreEqual(0f, silent[1]);
    }

    // Toggle 키 = F (GameSettingsRunner.FullscreenToggleKey).
    [Test]
    public void NextFullscreen_ToggleKeyF_Flips()
    {
        Assert.AreEqual(UnityEngine.InputSystem.Key.F, GameSettingsRunner.FullscreenToggleKey);
        Assert.IsTrue(GameSettings.NextFullscreen(false, ScreenKey.Toggle));
        Assert.IsFalse(GameSettings.NextFullscreen(true, ScreenKey.Toggle));
    }

    [Test]
    public void NextFullscreen_EscapeOnlyLeavesFullscreen()
    {
        Assert.IsFalse(GameSettings.NextFullscreen(true, ScreenKey.Escape));
        Assert.IsFalse(GameSettings.NextFullscreen(false, ScreenKey.Escape));
    }

    // Alt+Enter 는 막혀 있다: ScreenKey 에 Alt+Enter 값이 없고, 뒤집는 키는 Toggle(F) 하나, Escape 는 풀기만 한다.
    [Test]
    public void NextFullscreen_OnlyToggleFFlips_AltEnterHasNoKey()
    {
        CollectionAssert.AreEquivalent(new[] { ScreenKey.Toggle, ScreenKey.Escape }, Enum.GetValues(typeof(ScreenKey)));
        Assert.AreEqual(UnityEngine.InputSystem.Key.F, GameSettingsRunner.FullscreenToggleKey);
        Assert.AreNotEqual(UnityEngine.InputSystem.Key.Enter, GameSettingsRunner.FullscreenToggleKey);
        Assert.AreNotEqual(UnityEngine.InputSystem.Key.NumpadEnter, GameSettingsRunner.FullscreenToggleKey);

        foreach (ScreenKey key in Enum.GetValues(typeof(ScreenKey)))
        {
            bool flipsBothWays = GameSettings.NextFullscreen(false, key) && !GameSettings.NextFullscreen(true, key);
            Assert.AreEqual(key == ScreenKey.Toggle, flipsBothWays, key.ToString());
        }
    }

    [Test]
    public void EscapeOpensPause_OnlyInWindowedModeWithEscapeUnused()
    {
        // 창 모드의 Esc 는 지금처럼 일시 정지 메뉴를 여닫는다.
        Assert.IsTrue(GameSettings.EscapeOpensPause(false, false));
        // 전체 화면일 때의 Esc 는 창 모드로 푸는 일만 한다.
        Assert.IsFalse(GameSettings.EscapeOpensPause(true, false));
        // 같은 프레임에 설정 일꾼이 먼저 돌아 이미 창 모드로 풀었어도 그 누름에는 메뉴가 뜨지 않는다.
        Assert.IsFalse(GameSettings.EscapeOpensPause(false, true));
        Assert.IsFalse(GameSettings.EscapeOpensPause(true, true));
    }

    [Test]
    public void WindowedSize_NeverExceeds1920x1080()
    {
        Assert.AreEqual(new Vector2Int(1920, 1080), GameSettings.WindowedSize(2560, 1440));
        Assert.AreEqual(new Vector2Int(1920, 1080), GameSettings.WindowedSize(3840, 2160));
        Assert.AreEqual(new Vector2Int(1536, 864), GameSettings.WindowedSize(1920, 1080));
        foreach (var d in new[] { new Vector2Int(1366, 768), new Vector2Int(1920, 1200), new Vector2Int(2560, 1080), new Vector2Int(1280, 720) })
        {
            Vector2Int s = GameSettings.WindowedSize(d.x, d.y);
            Assert.LessOrEqual(s.x, Mathf.Min(d.x, 1920), d.ToString());
            Assert.LessOrEqual(s.y, Mathf.Min(d.y, 1080), d.ToString());
        }
    }
}
