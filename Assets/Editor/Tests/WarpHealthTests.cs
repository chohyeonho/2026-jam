// 공간의 왜곡 정도(WarpLevelLogic, WarpLevel)와 플레이어 체력(PlayerHealthLogic, PlayerHealth)을 확인한다:
// 털을 건드리기 전에는 왜곡이 0이고 체력이 줄지 않는다, 곡선은 가운데가 가장 높고 양 끝(안전 구역)이 정확히 0이고 그 사이에 평평한 단이 있다,
// 안전 구역에서는 체력이 줄지 않는다, 배경 일그러짐이 왜곡 층의 값을 읽는다,
// 왜곡이 클수록 체력이 빨리 준다, 체력은 0에서 멈추고 실패는 한 번만 난다, 정리가 끝나면 줄지 않는다, 빈 곡선이면 처음 곡선을 쓴다.
using BeforeJam.Flow;
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;

public class WarpHealthTests
{
    [Test]
    public void Curve_PeaksAtHalf_LowAtBothEnds_ShelvesBetween()
    {
        AnimationCurve curve = WarpLevelLogic.DefaultCurve();
        float peak = WarpLevelLogic.Evaluate(curve, 0.5f);
        Assert.AreEqual(1f, peak, 1e-3f);
        for (int i = 0; i <= 100; i++)
            Assert.LessOrEqual(WarpLevelLogic.Evaluate(curve, i / 100f), peak + 1e-4f, "진행도 " + i);

        // 안전 구역(0~0.05, 0.95~1)은 정확히 0이다.
        Assert.AreEqual(0f, WarpLevelLogic.Evaluate(curve, 0f));
        Assert.AreEqual(0f, WarpLevelLogic.Evaluate(curve, 0.03f));
        Assert.AreEqual(0f, WarpLevelLogic.Evaluate(curve, 0.97f));
        Assert.AreEqual(0f, WarpLevelLogic.Evaluate(curve, 1f));
        // 평평한 단.
        Assert.AreEqual(0.45f, WarpLevelLogic.Evaluate(curve, 0.2f), 0.02f);
        Assert.AreEqual(0.45f, WarpLevelLogic.Evaluate(curve, 0.8f), 0.02f);
        Assert.AreEqual(0.45f, WarpLevelLogic.Evaluate(curve, 0.1f), 0.02f);
        Assert.AreEqual(0.45f, WarpLevelLogic.Evaluate(curve, 0.9f), 0.02f);
        // 언덕은 단보다 높고 꼭대기보다 낮다.
        foreach (float p in new[] { 0.4f, 0.6f })
        {
            float v = WarpLevelLogic.Evaluate(curve, p);
            Assert.Greater(v, 0.45f + 0.01f, "진행도 " + p);
            Assert.Less(v, 1f - 0.01f, "진행도 " + p);
        }
    }

    [Test]
    public void Curve_MatchesTheBackdropFallbackFormula()
    {
        // 왜곡 층이 없을 때 배경이 쓰는 옛 셈(BackdropWarpLogic.LevelFor)과 처음 곡선은 같은 꼴이다. 계단 자리(0.05, 0.95)만 뺀다.
        AnimationCurve curve = WarpLevelLogic.DefaultCurve();
        for (int i = 0; i <= 100; i++)
        {
            if (i == 5 || i == 95) continue;
            float p = i / 100f;
            Assert.AreEqual(BackdropWarpLogic.LevelFor(p), WarpLevelLogic.Evaluate(curve, p), 2e-3f, "진행도 " + i);
        }
    }

    [Test]
    public void SafeZones_DoNotDrainHealth()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        var host = new GameObject("WarpSafeZoneTest");
        bool wasRunning = PuzzleFlow.IsRunning;
        try
        {
            PuzzleFlow.IsRunning = false;
            WarpLevel warp = WarpLevel.Attach(host, settings, null, null);
            PlayerHealth player = PlayerHealth.Attach(host, settings, warp, null, null);
            warp.MarkTouched();

            // 앞 안전 구역(진행도 0.03): 털을 건드린 뒤에도 왜곡 0, 체력 그대로.
            for (int i = 0; i < 20; i++)
            {
                warp.Step(1f, 0.03f, false);
                player.Tick(10f);
            }
            Assert.AreEqual(0f, warp.Level);
            Assert.AreEqual(settings.playerHealthTotal, player.Health);

            // 뒤 안전 구역(진행도 0.97)도 같다.
            for (int i = 0; i < 20; i++)
            {
                warp.Step(1f, 0.97f, false);
                player.Tick(10f);
            }
            Assert.AreEqual(0f, warp.Level);
            Assert.AreEqual(settings.playerHealthTotal, player.Health);

            // 안전 구역을 벗어나면(진행도 0.2, 단 0.45) 준다.
            warp.Step(5f, 0.2f, false);
            Assert.AreEqual(0.45f, warp.Level, 0.02f);
            player.Tick(4f);
            Assert.Less(player.Health, settings.playerHealthTotal);
        }
        finally
        {
            PuzzleFlow.IsRunning = wasRunning;
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(settings);
        }
    }

    [Test]
    public void Backdrop_ReadsTheWarpLayer_WhenThereIsOne()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        var host = new GameObject("BackdropWarpSourceTest");
        try
        {
            WarpLevel warp = WarpLevel.Attach(host, settings, null, null);
            BallBackdropWarp backdropWarp = host.AddComponent<BallBackdropWarp>();
            backdropWarp.Init(null, null, null, null, settings, null);

            // 왜곡 층을 잇기 전에는 옛 셈이다.
            Assert.IsFalse(backdropWarp.ReadsWarpLevel);
            backdropWarp.UseWarpLevel(warp);
            Assert.IsTrue(backdropWarp.ReadsWarpLevel);
            // 왜곡과 체력을 끄면 옛 셈으로 돌아간다.
            settings.warpHealthEnabled = false;
            Assert.IsFalse(backdropWarp.ReadsWarpLevel);
            settings.warpHealthEnabled = true;
            backdropWarp.UseWarpLevel(null);
            Assert.IsFalse(backdropWarp.ReadsWarpLevel);
        }
        finally
        {
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(settings);
        }
    }

    [Test]
    public void EmptyCurve_FallsBackToDefault()
    {
        Assert.AreEqual(1f, WarpLevelLogic.Evaluate(null, 0.5f), 1e-3f);
        Assert.AreEqual(1f, WarpLevelLogic.Evaluate(new AnimationCurve(), 0.5f), 1e-3f);
        Assert.AreEqual(0.45f, WarpLevelLogic.Evaluate(new AnimationCurve(), 0.2f), 0.02f);
        Assert.AreEqual(0f, WarpLevelLogic.Evaluate(new AnimationCurve(), 0.97f));

        // 값 에셋의 처음 곡선은 비어 있지 않다.
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        try
        {
            Assert.IsFalse(WarpLevelLogic.IsEmpty(settings.warpByProgress));
            Assert.IsTrue(settings.warpHealthEnabled);
            Assert.AreEqual(100f, settings.playerHealthTotal);
            Assert.AreEqual(2.5f, settings.warpDrainPerSecond);
        }
        finally
        {
            Object.DestroyImmediate(settings);
        }
    }

    [Test]
    public void Raw_IsZero_UntilTouched_AndAfterClear()
    {
        AnimationCurve curve = WarpLevelLogic.DefaultCurve();
        Assert.AreEqual(0f, WarpLevelLogic.Raw(curve, 0.5f, false, false, true));
        Assert.AreEqual(1f, WarpLevelLogic.Raw(curve, 0.5f, true, false, true), 1e-3f);
        Assert.AreEqual(0f, WarpLevelLogic.Raw(curve, 0.5f, true, true, true));
        Assert.AreEqual(0f, WarpLevelLogic.Raw(curve, 0.5f, true, false, false));
    }

    [Test]
    public void Follow_MovesTowardTarget_WithoutOvershoot()
    {
        float after = WarpLevelLogic.Follow(0f, 1f, 0.2f, 0.1f);
        Assert.Greater(after, 0f);
        Assert.Less(after, 1f);
        Assert.AreEqual(1f, WarpLevelLogic.Follow(0f, 1f, 0.2f, 5f), 1e-3f);
        Assert.AreEqual(1f, WarpLevelLogic.Follow(0f, 1f, 0f, 0.01f));
    }

    [Test]
    public void Drain_IsFasterWithHigherWarp_AndNeverBelowZero()
    {
        float low = PlayerHealthLogic.Drain(100f, 0.1f, 2.5f, 4f);
        float high = PlayerHealthLogic.Drain(100f, 1f, 2.5f, 4f);
        Assert.AreEqual(99f, low, 1e-4f);
        Assert.AreEqual(90f, high, 1e-4f);
        Assert.Less(high, low);
        Assert.AreEqual(100f, PlayerHealthLogic.Drain(100f, 0f, 2.5f, 1000f));
        Assert.AreEqual(0f, PlayerHealthLogic.Drain(100f, 1f, 2.5f, 1000f));
        Assert.AreEqual(0f, PlayerHealthLogic.Fraction(100f, PlayerHealthLogic.Drain(100f, 1f, 2.5f, 1000f)));
        // 꼭대기에 계속 머물면 40초에 다한다.
        Assert.AreEqual(0f, PlayerHealthLogic.Drain(100f, 1f, 2.5f, 40f), 1e-3f);
        Assert.Greater(PlayerHealthLogic.Drain(100f, 1f, 2.5f, 39.9f), 0f);
    }

    [Test]
    public void Layers_StayAtZeroWarp_AndFullHealth_UntilTheFieldIsCombed()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        var host = new GameObject("WarpHealthTest");
        bool wasRunning = PuzzleFlow.IsRunning;
        try
        {
            PuzzleFlow.IsRunning = false;
            SphereField field = host.AddComponent<SphereField>();
            field.Init(settings);
            WarpLevel warp = WarpLevel.Attach(host, settings, field, null);
            PlayerHealth player = PlayerHealth.Attach(host, settings, warp, null, null);

            // 건드리기 전: 진행도가 무엇이든 왜곡 0, 체력 그대로.
            for (int i = 0; i < 50; i++)
            {
                warp.Step(1f, 0.5f, false);
                player.Tick(1f);
            }
            Assert.IsFalse(warp.Touched);
            Assert.AreEqual(0f, warp.Raw);
            Assert.AreEqual(0f, warp.Level);
            Assert.AreEqual(settings.playerHealthTotal, player.Health);

            // 장을 새로 만드는 것은 빗질이 아니다.
            field.Init(settings);
            Assert.IsFalse(warp.Touched);

            // 빗질이 장을 바꾼 뒤부터 곡선 값을 쓴다.
            field.NotifyChanged();
            Assert.IsTrue(warp.Touched);
            warp.Step(5f, 0.5f, false);
            Assert.AreEqual(1f, warp.Raw, 1e-3f);
            Assert.AreEqual(1f, warp.Level, 1e-2f);
            player.Tick(4f);
            Assert.Less(player.Health, settings.playerHealthTotal);

            // 정리가 끝나면 왜곡이 0으로 풀린다.
            warp.Step(5f, 1f, true);
            Assert.AreEqual(0f, warp.Raw);
            Assert.AreEqual(0f, warp.Level, 1e-2f);

            // 다시 열면(Init) 건드리지 않은 처음 상태다.
            warp.Init(settings, field, null);
            Assert.IsFalse(warp.Touched);
            Assert.AreEqual(0f, warp.Level);
        }
        finally
        {
            PuzzleFlow.IsRunning = wasRunning;
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(settings);
        }
    }

    [Test]
    public void Health_StopsAtZero_AndFailsThePuzzleOnce_OnlyWhenOpenedByFlow()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        var host = new GameObject("PlayerHealthTest");
        int finished = 0;
        bool lastCleared = true;
        System.Action<bool> onFinished = cleared => { finished++; lastCleared = cleared; };
        bool wasRunning = PuzzleFlow.IsRunning;
        PuzzleFlow.Finished += onFinished;
        try
        {
            settings.playerHealthTotal = 10f;
            settings.warpDrainPerSecond = 5f;

            // 혼자 연 씬: 0에서 멈추고 퍼즐을 끝내지 않는다.
            PuzzleFlow.IsRunning = false;
            PlayerHealth player = PlayerHealth.Attach(host, settings, null, null, null);
            player.Step(1f, 1f, false);
            Assert.AreEqual(5f, player.Health, 1e-4f);
            player.Step(1f, 1f, false);
            player.Step(5f, 1f, false);
            Assert.AreEqual(0f, player.Health);
            Assert.IsTrue(player.IsDead);
            Assert.IsTrue(player.HasFailed);
            Assert.AreEqual(0, finished);

            // 다시 열면(Init) 가득 찬다. 퍼즐로 열렸으면 0에서 실패를 한 번만 부른다.
            player.Init(settings, null, null, null);
            Assert.AreEqual(10f, player.Health);
            Assert.IsFalse(player.HasFailed);
            PuzzleFlow.IsRunning = true;
            player.Step(3f, 1f, false);
            player.Step(3f, 1f, false);
            player.Step(3f, 1f, false);
            Assert.AreEqual(0f, player.Health);
            Assert.AreEqual(1, finished);
            Assert.IsFalse(lastCleared);
            Assert.IsFalse(PuzzleFlow.IsRunning);

            // 정리가 끝난 뒤에는 줄지 않고 실패도 부르지 않는다.
            player.Init(settings, null, null, null);
            PuzzleFlow.IsRunning = true;
            player.Step(100f, 1f, true);
            Assert.AreEqual(10f, player.Health);
            Assert.IsFalse(player.HasFailed);
            Assert.AreEqual(1, finished);
            Assert.IsTrue(PuzzleFlow.IsRunning);

            // 끄면 줄지 않는다.
            settings.warpHealthEnabled = false;
            player.Init(settings, null, null, null);
            player.Step(100f, 1f, false);
            Assert.AreEqual(10f, player.Health);
            Assert.IsFalse(player.IsDead);
            Assert.AreEqual(1, finished);
        }
        finally
        {
            PuzzleFlow.Finished -= onFinished;
            PuzzleFlow.IsRunning = wasRunning;
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(settings);
        }
    }
}
