using System;
using System.IO;
using System.Text;
using BeforeJam.Core;
using NUnit.Framework;
using UnityEngine;

public class SettingsCoreTests
{
    const string RecordFolder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1";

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

    [Test]
    public void WritesVolumeRecord()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"{HeadCommit()} {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine("믹서 없이: VolumeBoost 가 표본에 곱하는 배율(전체 x 그룹)과 그에 해당하는 dB");
        foreach (int p in new[] { 200, 100, 0 })
        {
            sb.AppendLine($"{p}%: 배율 {GameSettings.PercentToGain(p):0.####}, {GameSettings.PercentToDb(p):0.####} dB");
        }

        sb.AppendLine($"전체 200% x 배경음 100%: 배율 {GameSettings.CombinedGain(200, 100):0.####}");
        sb.AppendLine($"전체 200% x 효과음 200%: 배율 {GameSettings.CombinedGain(200, 200):0.####} (표본은 -1 에서 1 로 잘린다)");
        sb.AppendLine($"전체 0% x 효과음 200%: 배율 {GameSettings.CombinedGain(0, 200):0.####}");
        var probe = new[] { 0.25f, 0.75f };
        VolumeBoost.Scale(probe, GameSettings.PercentToGain(200));
        sb.AppendLine($"표본 0.25, 0.75 에 200%: {probe[0]:0.####}, {probe[1]:0.####}");
        probe = new[] { 0.25f, 0.75f };
        VolumeBoost.Scale(probe, GameSettings.PercentToGain(0));
        sb.AppendLine($"표본 0.25, 0.75 에 0%: {probe[0]:0.####}, {probe[1]:0.####}");

        if (Directory.Exists(RecordFolder))
        {
            File.WriteAllText(Path.Combine(RecordFolder, "설정_소리값.txt"), sb.ToString(), new UTF8Encoding(false));
        }

        Assert.AreEqual(2f, GameSettings.PercentToGain(200), 1e-6f);
    }

    static string HeadCommit()
    {
        try
        {
            string git = Path.Combine(Directory.GetParent(Application.dataPath).FullName, ".git");
            string dir = git;
            if (File.Exists(git))
            {
                string line = File.ReadAllText(git).Trim();
                if (line.StartsWith("gitdir:"))
                {
                    dir = line.Substring("gitdir:".Length).Trim();
                }
            }

            string head = File.ReadAllText(Path.Combine(dir, "HEAD")).Trim();
            if (head.StartsWith("ref:"))
            {
                return head;
            }

            return head.Length >= 7 ? head.Substring(0, 7) : head;
        }
        catch (Exception e)
        {
            return "commit unknown (" + e.GetType().Name + ")";
        }
    }
}
