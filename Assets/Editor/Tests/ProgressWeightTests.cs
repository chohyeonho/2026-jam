// 진행률 가중치(HairyBallGoal.ProgressWeight, ShownAchievement)를 확인한다: 0은 0, 1은 1, 늘 오르기만 한다, 볼록한 꼴이다,
// 정리가 끝나는 때가 가중치 앞과 같다, 봇이 한 판 빗으며 잰 곡선에 씌우면 곧은 선에서 벗어나는 폭이 작다, 값 에셋과 기본값이 같다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class ProgressWeightTests
{
    const float Power = HairyBallGoal.DefaultWeightPower;

    // 가중치를 주기 전에 잰 곡선(느낌표 자리에서 꼬리 쪽으로 30도 긋는 봇, 빗질 42번에 정리 끝): 빗은 양(빗질 수 / 42)과 그때의 가중치 앞 값(날것 / 0.9).
    static readonly float[] CombedShare = { 0f, 0.048f, 0.095f, 0.143f, 0.190f, 0.238f, 0.310f, 0.357f, 0.405f, 0.452f, 0.500f, 0.548f, 0.595f, 0.643f, 0.690f, 0.762f, 0.810f, 0.857f, 0.905f, 0.952f, 1f };
    static readonly float[] BeforeWeight = { 0f, 0.0690f, 0.1716f, 0.2467f, 0.3169f, 0.4009f, 0.4762f, 0.5610f, 0.6354f, 0.6703f, 0.6894f, 0.7339f, 0.7419f, 0.7730f, 0.8060f, 0.8555f, 0.8833f, 0.9145f, 0.9426f, 0.9871f, 1f };

    [Test]
    public void Zero_IsZero_One_IsOne()
    {
        foreach (float power in new[] { 1f, Power, 3f, 6f })
        {
            Assert.AreEqual(0f, HairyBallGoal.ProgressWeight(0f, power), "power " + power);
            Assert.AreEqual(1f, HairyBallGoal.ProgressWeight(1f, power), "power " + power);
            Assert.AreEqual(0f, HairyBallGoal.ProgressWeight(-0.5f, power), "power " + power);
            Assert.AreEqual(1f, HairyBallGoal.ProgressWeight(1.5f, power), "power " + power);
            Assert.AreEqual(0f, HairyBallGoal.ShownAchievement(0f, power), "power " + power);
            Assert.AreEqual(1f, HairyBallGoal.ShownAchievement(1f, power), "power " + power);
        }
    }

    [Test]
    public void PowerOne_ChangesNothing()
    {
        for (int i = 0; i <= 100; i++) Assert.AreEqual(i / 100f, HairyBallGoal.ProgressWeight(i / 100f, 1f), 1e-6f);
    }

    [Test]
    public void AlwaysRises_AndIsConvex()
    {
        float last = -1f;
        float lastStep = 0f;
        for (int i = 0; i <= 1000; i++)
        {
            float value = i / 1000f;
            float weighted = HairyBallGoal.ProgressWeight(value, Power);
            Assert.Greater(weighted, last, "value " + value);
            // 볼록한 꼴: 곧은 선 밑에 있고, 한 걸음에 오르는 폭이 뒤로 갈수록 커진다.
            Assert.LessOrEqual(weighted, value + 1e-6f, "value " + value);
            if (i > 0)
            {
                Assert.GreaterOrEqual(weighted - last, lastStep - 1e-5f, "value " + value);
                lastStep = weighted - last;
            }
            last = weighted;
        }
        // 보이는 값(정리 끝에서 1로 붙는 것까지)도 내려가지 않는다.
        last = 0f;
        for (int i = 0; i <= 2000; i++)
        {
            float shown = HairyBallGoal.ShownAchievement(i / 2000f, Power);
            Assert.GreaterOrEqual(shown, last, "value " + i / 2000f);
            last = shown;
        }
    }

    [Test]
    public void ClearComesAtTheSameMoment_AsBeforeTheWeight()
    {
        // 가중치 앞 값이 100으로 보이는 때(정리 끝)가 가중치 뒤에도 100이고, 그 앞은 100이 아니다.
        for (int i = 0; i <= 3000; i++)
        {
            float before = 0.97f + i * 0.00001f;
            float shown = HairyBallGoal.ShownAchievement(before, Power);
            Assert.AreEqual(HairyBallGoal.IsClearAt(before), HairyBallGoal.IsClearAt(shown), "before " + before);
            Assert.AreEqual(HairyBallGoal.IsClearAt(shown), HairyBallGoal.ShownPercent(shown) == 100, "before " + before);
        }
        Assert.IsFalse(HairyBallGoal.IsClearAt(HairyBallGoal.ShownAchievement(0.994f, Power)));
        Assert.IsTrue(HairyBallGoal.IsClearAt(HairyBallGoal.ShownAchievement(0.996f, Power)));
        // 날것에서 시작해도 같다: 기본 clearAt 0.9에서 날것 0.9는 정리 끝이다.
        Assert.AreEqual(1f, HairyBallGoal.ShownAchievement(HairyBallGoal.VisibleAchievement(0.9f, HairyBallGoal.DefaultClearAt), Power));
    }

    [Test]
    public void MeasuredBotCurve_StaysNearTheStraightLine()
    {
        float before = 0f, after = 0f;
        for (int i = 0; i < CombedShare.Length; i++)
        {
            before = Mathf.Max(before, Mathf.Abs(BeforeWeight[i] - CombedShare[i]));
            after = Mathf.Max(after, Mathf.Abs(HairyBallGoal.ShownAchievement(BeforeWeight[i], Power) - CombedShare[i]));
        }
        // 가중치 앞에는 곧은 선에서 0.23까지 벗어났다. 가중치 뒤에는 0.08 안이다.
        Assert.Greater(before, 0.2f);
        Assert.Less(after, 0.08f, "곧은 선에서 벗어나는 가장 큰 폭 " + after);
    }

    [Test]
    public void SettingsAndAsset_HoldTheSamePower()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        try
        {
            Assert.AreEqual(Power, settings.progressWeightPower);
        }
        finally
        {
            Object.DestroyImmediate(settings);
        }
        var asset = AssetDatabase.LoadAssetAtPath<HairyBallSettings>("Assets/ScriptableObjects/HairyBall/BallCatSettings.asset");
        Assert.IsNotNull(asset);
        Assert.AreEqual(Power, asset.progressWeightPower, 1e-6f);
    }
}
