// 솟는 털의 셈(HairSpikeLogic)과 값을 확인한다. 솟는 털은 일반 털보다 길고, 그 지점 둘레 털을 어둡게 미는 값은 0보다 크다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class HairSpikeLogicTests
{
    static readonly string[] AssetPaths =
    {
        "Assets/ScriptableObjects/HairyBall/HairyBallSettings.asset",
        "Assets/ScriptableObjects/HairyBall/BallCatSettings.asset",
    };

    [Test]
    public void SpikeHair_IsLongerThanPlainHair_WithDefaultSettings()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        try
        {
            Assert.Greater(HairSpikeLogic.SpikeLength(settings), settings.hairLength);
            Assert.Greater(settings.spikeLengthScale, 1f);
        }
        finally
        {
            Object.DestroyImmediate(settings);
        }
    }

    [Test]
    public void SpikeHair_IsLongerThanPlainHair_InBothAssets()
    {
        foreach (string path in AssetPaths)
        {
            var settings = AssetDatabase.LoadAssetAtPath<HairyBallSettings>(path);
            Assert.IsNotNull(settings, path);
            float spike = HairSpikeLogic.SpikeLength(settings);
            Assert.Greater(spike, settings.hairLength * 1.5f, path);
            Assert.LessOrEqual(spike, HairSpikeLogic.MaxLength + 1e-6f, path);
        }
    }

    [Test]
    public void SpikeDarken_IsAboveZero()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        try
        {
            Assert.Greater(settings.spikeDarken, 0f);
            Assert.Greater(HairSpikeLogic.Darken(settings.spikeDarken, 1f), 0f);
            Assert.AreEqual(0f, HairSpikeLogic.Darken(settings.spikeDarken, 0f));
        }
        finally
        {
            Object.DestroyImmediate(settings);
        }
        foreach (string path in AssetPaths)
        {
            var asset = AssetDatabase.LoadAssetAtPath<HairyBallSettings>(path);
            Assert.IsNotNull(asset, path);
            Assert.Greater(asset.spikeDarken, 0f, path);
        }
    }

    [Test]
    public void SpikeLength_NeverFallsBelowPlainHair()
    {
        // 배율이 1 아래로 적혀 있어도, 가닥 기본 길이가 위 한도보다 길어도 솟는 털이 더 길다.
        Assert.Greater(HairSpikeLogic.SpikeLength(0.075f, 0.8f), 0.075f);
        Assert.Greater(HairSpikeLogic.SpikeLength(0.3f, 1.7f), 0.3f);
    }
}
