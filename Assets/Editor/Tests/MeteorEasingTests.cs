// 별똥별 숨은 완화(MeteorEasing): 60초에 질 때마다 별똥별 간격의 하한과 상한이 둘 다 1.2배씩 커지고, 세 번에서 멈추는지.
// '처음부터' 새 게임에서 처음 값으로 돌아오고, 이어하기에서는 진 횟수가 그대로인지.
// 편집기의 PlayerPrefs를 더럽히지 않도록 쓰는 두 열쇠(진 횟수, 이어하기)는 시험 앞뒤로 되살린다.
using BeforeJam.HairyBall;
using BeforeJam.VN;
using NUnit.Framework;
using UnityEngine;

public class MeteorEasingTests
{
    const float Eps = 1e-4f;

    bool hadLosses;
    int savedLosses;
    bool hadProgress;
    int savedProgress;
    HairyBallSettings settings;
    GameObject host;

    [SetUp]
    public void SetUp()
    {
        hadLosses = PlayerPrefs.HasKey(MeteorEasing.LossesKey);
        savedLosses = PlayerPrefs.GetInt(MeteorEasing.LossesKey, 0);
        hadProgress = PlayerPrefs.HasKey(VnContinue.Key);
        savedProgress = PlayerPrefs.GetInt(VnContinue.Key, 0);
        PlayerPrefs.DeleteKey(MeteorEasing.LossesKey);
        settings = ScriptableObject.CreateInstance<HairyBallSettings>();
    }

    [TearDown]
    public void TearDown()
    {
        if (host != null) Object.DestroyImmediate(host);
        if (settings != null) Object.DestroyImmediate(settings);
        if (hadLosses) PlayerPrefs.SetInt(MeteorEasing.LossesKey, savedLosses); else PlayerPrefs.DeleteKey(MeteorEasing.LossesKey);
        if (hadProgress) PlayerPrefs.SetInt(VnContinue.Key, savedProgress); else PlayerPrefs.DeleteKey(VnContinue.Key);
        PlayerPrefs.Save();
    }

    [Test]
    public void Settings_StepIs1_2_AndStopsAtThree_BaseIntervalUntouched()
    {
        Assert.AreEqual(1.2f, settings.meteorEasingStep, Eps);
        Assert.AreEqual(3, settings.meteorEasingMaxLosses);
        Assert.AreEqual(8f, settings.meteorIntervalSeconds, Eps);
    }

    [Test]
    public void Bounds_ZeroToFourLosses_BothGrowAndStopAtThree()
    {
        float[] expected = { 8f, 9.6f, 11.52f, 13.824f, 13.824f };
        float lastLow = 0f, lastHigh = 0f;
        for (int losses = 0; losses <= 4; losses++)
        {
            MeteorEasing.Bounds(settings, losses, out float low, out float high);
            Assert.AreEqual(expected[losses], low, Eps, "하한, 진 횟수 " + losses);
            Assert.AreEqual(expected[losses], high, Eps, "상한, 진 횟수 " + losses);
            if (losses >= 1 && losses <= 3)
            {
                Assert.Greater(low, lastLow, "하한이 커진다, 진 횟수 " + losses);
                Assert.Greater(high, lastHigh, "상한이 커진다, 진 횟수 " + losses);
            }
            if (losses == 4)
            {
                Assert.AreEqual(lastLow, low, Eps, "네 번째부터 하한은 그대로");
                Assert.AreEqual(lastHigh, high, Eps, "네 번째부터 상한은 그대로");
            }
            lastLow = low;
            lastHigh = high;
        }
    }

    [Test]
    public void Bounds_DifferentLowAndHigh_BothMultipliedSoMiddleGrows()
    {
        MeteorEasing.Bounds(6f, 10f, 0, 1.2f, 3, out float low0, out float high0);
        MeteorEasing.Bounds(6f, 10f, 2, 1.2f, 3, out float low2, out float high2);
        Assert.AreEqual(6f, low0, Eps);
        Assert.AreEqual(10f, high0, Eps);
        Assert.AreEqual(6f * 1.44f, low2, Eps);
        Assert.AreEqual(10f * 1.44f, high2, Eps);
        Assert.Greater((low2 + high2) * 0.5f, (low0 + high0) * 0.5f);
    }

    [Test]
    public void Multiplier_NegativeLossesIsOne_MaxAt1_728()
    {
        Assert.AreEqual(1f, MeteorEasing.Multiplier(-2, 1.2f, 3), Eps);
        Assert.AreEqual(1.728f, MeteorEasing.Multiplier(3, 1.2f, 3), Eps);
        Assert.AreEqual(1.728f, MeteorEasing.Multiplier(10, 1.2f, 3), Eps);
    }

    [Test]
    public void AddLoss_CountsUpInOneKey()
    {
        Assert.AreEqual(0, MeteorEasing.Losses);
        MeteorEasing.AddLoss();
        MeteorEasing.AddLoss();
        Assert.AreEqual(2, MeteorEasing.Losses);
        Assert.AreEqual(2, PlayerPrefs.GetInt(MeteorEasing.LossesKey, 0));
    }

    [Test]
    public void NewGame_ResetsToBaseInterval()
    {
        MeteorEasing.AddLoss();
        MeteorEasing.AddLoss();
        MeteorEasing.AddLoss();
        host = new GameObject("MeteorEasingTests");
        var menu = host.AddComponent<VnMainMenu>();
        menu.StartNew();
        Assert.AreEqual(0, MeteorEasing.Losses);
        var meteor = host.AddComponent<MeteorTangle>();
        meteor.Init(null);
        Assert.AreEqual(0, meteor.EasingLosses);
        MeteorEasing.Bounds(settings, meteor.EasingLosses, out float low, out float high);
        Assert.AreEqual(8f, low, Eps);
        Assert.AreEqual(8f, high, Eps);
    }

    [Test]
    public void Continue_KeepsLosses()
    {
        MeteorEasing.AddLoss();
        MeteorEasing.AddLoss();
        PlayerPrefs.SetInt(VnContinue.Key, VnContinue.MinigameReached);
        host = new GameObject("MeteorEasingTests");
        var menu = host.AddComponent<VnMainMenu>();
        menu.Continue();
        Assert.AreEqual(2, MeteorEasing.Losses);
        var meteor = host.AddComponent<MeteorTangle>();
        meteor.Init(null);
        Assert.AreEqual(2, meteor.EasingLosses);
        MeteorEasing.Bounds(settings, meteor.EasingLosses, out float low, out float high);
        Assert.AreEqual(11.52f, low, Eps);
        Assert.AreEqual(11.52f, high, Eps);
    }
}
