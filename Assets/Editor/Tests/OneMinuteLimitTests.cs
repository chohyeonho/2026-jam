// 시간 제한(PlayerHealthLogic, PlayerHealth)을 확인한다:
// 빗기 전에는 시간이 흐르지 않는다, 처음 빗은 뒤부터 흐른다, 60초에 실패다(퍼즐로 열렸으면 한 번만),
// 정리가 끝나면 멈춘다, 일그러짐(왜곡 정도)은 시간을 깎지 않는다, 값 에셋 둘의 제한이 60초다.
using BeforeJam.Flow;
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class OneMinuteLimitTests
{
    [Test]
    public void Logic_DoesNotRun_BeforeTheFirstComb()
    {
        Assert.AreEqual(0f, PlayerHealthLogic.Elapse(0f, 60f, 30f, false, false));
        Assert.AreEqual(0f, PlayerHealthLogic.Elapse(0f, 60f, 1000f, false, false));
        Assert.AreEqual(60f, PlayerHealthLogic.Remaining(60f, 0f));
        Assert.IsFalse(PlayerHealthLogic.IsOver(60f, 0f, false));
    }

    [Test]
    public void Logic_RunsEvenly_FromTheFirstComb()
    {
        float elapsed = PlayerHealthLogic.Elapse(0f, 60f, 20f, true, false);
        Assert.AreEqual(20f, elapsed, 1e-4f);
        Assert.AreEqual(40f, PlayerHealthLogic.Remaining(60f, elapsed), 1e-4f);
        Assert.AreEqual(2f / 3f, PlayerHealthLogic.Fraction(60f, PlayerHealthLogic.Remaining(60f, elapsed)), 1e-4f);
        elapsed = PlayerHealthLogic.Elapse(elapsed, 60f, 10f, true, false);
        Assert.AreEqual(0.5f, PlayerHealthLogic.Fraction(60f, PlayerHealthLogic.Remaining(60f, elapsed)), 1e-4f);
    }

    [Test]
    public void Logic_FailsAtSixtySeconds_AndNeverGoesPast()
    {
        Assert.IsFalse(PlayerHealthLogic.IsOver(60f, PlayerHealthLogic.Elapse(0f, 60f, 59.9f, true, false), false));
        float atLimit = PlayerHealthLogic.Elapse(0f, 60f, 60f, true, false);
        Assert.AreEqual(60f, atLimit, 1e-4f);
        Assert.IsTrue(PlayerHealthLogic.IsOver(60f, atLimit, false));
        Assert.AreEqual(60f, PlayerHealthLogic.Elapse(0f, 60f, 1000f, true, false));
        Assert.AreEqual(0f, PlayerHealthLogic.Remaining(60f, 1000f));
    }

    [Test]
    public void Logic_StopsWhenCleared()
    {
        float elapsed = PlayerHealthLogic.Elapse(0f, 60f, 25f, true, false);
        Assert.AreEqual(elapsed, PlayerHealthLogic.Elapse(elapsed, 60f, 1000f, true, true));
        Assert.IsFalse(PlayerHealthLogic.IsOver(60f, elapsed, true));
        // 시간이 다 된 값이어도 정리가 끝났으면 실패가 아니다.
        Assert.IsFalse(PlayerHealthLogic.IsOver(60f, 60f, true));
    }

    [Test]
    public void Layer_WaitsForTheFirstComb_AndWarpDoesNotShortenTheTime()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        var host = new GameObject("OneMinuteLimitTest");
        bool wasRunning = PuzzleFlow.IsRunning;
        try
        {
            PuzzleFlow.IsRunning = false;
            Assert.AreEqual(60f, settings.timeLimitSeconds);
            WarpLevel warp = WarpLevel.Attach(host, settings, null, null);
            PlayerHealth player = PlayerHealth.Attach(host, settings, warp, null, null);

            // 빗기 전: 아무리 지나도 가득 차 있다.
            for (int i = 0; i < 50; i++) player.Tick(10f);
            Assert.AreEqual(60f, player.Health);
            Assert.AreEqual(1f, player.Fraction);
            Assert.IsFalse(player.HasFailed);

            // 처음 빗은 뒤: 일그러짐이 가장 심한 진행도 0.5에서 10초.
            warp.MarkTouched();
            warp.Step(5f, 0.5f, false);
            Assert.AreEqual(1f, warp.Level, 1e-2f);
            player.Tick(10f);
            Assert.AreEqual(50f, player.Health, 1e-4f);

            // 일그러짐이 0인 안전 구역(진행도 0.03)에서도 10초에 똑같이 10초가 준다.
            warp.Step(5f, 0.03f, false);
            Assert.AreEqual(0f, warp.Level, 1e-2f);
            player.Tick(10f);
            Assert.AreEqual(40f, player.Health, 1e-4f);
            Assert.AreEqual(2f / 3f, player.Fraction, 1e-4f);

            // 다시 열면(Init) 가득 찬다.
            player.Init(settings, warp, null, null);
            Assert.AreEqual(60f, player.Health);
        }
        finally
        {
            PuzzleFlow.IsRunning = wasRunning;
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(settings);
        }
    }

    [Test]
    public void Layer_FailsThePuzzleOnce_AtTheLimit_AndStopsWhenCleared()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        var host = new GameObject("OneMinuteLimitFailTest");
        int finished = 0;
        bool lastCleared = true;
        System.Action<bool> onFinished = cleared => { finished++; lastCleared = cleared; };
        bool wasRunning = PuzzleFlow.IsRunning;
        PuzzleFlow.Finished += onFinished;
        try
        {
            // 혼자 연 씬: 60초에 0에서 멈추고 퍼즐을 끝내지 않는다.
            PuzzleFlow.IsRunning = false;
            PlayerHealth player = PlayerHealth.Attach(host, settings, null, null, null);
            player.Step(59f, true, false);
            Assert.AreEqual(1f, player.Health, 1e-4f);
            Assert.IsFalse(player.IsDead);
            player.Step(1f, true, false);
            player.Step(5f, true, false);
            Assert.AreEqual(0f, player.Health);
            Assert.IsTrue(player.IsDead);
            Assert.IsTrue(player.HasFailed);
            Assert.AreEqual(0, finished);

            // 퍼즐로 열렸으면 60초에 실패를 한 번만 부른다.
            player.Init(settings, null, null, null);
            Assert.IsFalse(player.HasFailed);
            PuzzleFlow.IsRunning = true;
            player.Step(30f, true, false);
            Assert.AreEqual(0, finished);
            player.Step(30f, true, false);
            player.Step(30f, true, false);
            Assert.AreEqual(0f, player.Health);
            Assert.AreEqual(1, finished);
            Assert.IsFalse(lastCleared);
            Assert.IsFalse(PuzzleFlow.IsRunning);

            // 정리가 끝나면 멈춘다: 20초 쓴 뒤 클리어하면 더 줄지 않고 실패도 부르지 않는다.
            player.Init(settings, null, null, null);
            PuzzleFlow.IsRunning = true;
            player.Step(20f, true, false);
            player.Step(1000f, true, true);
            Assert.AreEqual(40f, player.Health, 1e-4f);
            Assert.IsFalse(player.HasFailed);
            Assert.AreEqual(1, finished);
            Assert.IsTrue(PuzzleFlow.IsRunning);

            // 끄면 흐르지 않는다.
            settings.warpHealthEnabled = false;
            player.Init(settings, null, null, null);
            player.Step(1000f, true, false);
            Assert.AreEqual(60f, player.Health);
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

    // 오른쪽 끌기로 공을 돌리기만 하면(OrbitCamera.Turn) 장이 바뀌지 않아 시간이 흐르지 않는다. 빗질 한 번(HairyBallBrush.Stroke) 뒤부터 흐른다.
    [Test]
    public void Turning_Only_DoesNotStartTheClock()
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        var host = new GameObject("OneMinuteLimitTurnTest");
        var cameraHost = new GameObject("OneMinuteLimitTurnTestCamera");
        bool wasRunning = PuzzleFlow.IsRunning;
        try
        {
            PuzzleFlow.IsRunning = false;
            var field = host.AddComponent<SphereField>();
            field.Init(settings);
            var brush = host.AddComponent<HairyBallBrush>();
            brush.Init(field, settings, null, null);
            WarpLevel warp = WarpLevel.Attach(host, settings, field, null);
            PlayerHealth player = PlayerHealth.Attach(host, settings, warp, null, null);
            var orbit = cameraHost.AddComponent<OrbitCamera>();
            orbit.Target = host.transform;

            // 돌리기만: 끌기 사이사이 1초씩, 모두 5초를 보낸다.
            Quaternion before = host.transform.rotation;
            for (int i = 0; i < 5; i++)
            {
                orbit.Turn(new Vector2(40f, 15f));
                orbit.Turn(new Vector2(-10f, 30f));
                player.Tick(1f);
            }
            float afterTurning = player.Elapsed;
            Assert.Greater(Quaternion.Angle(before, host.transform.rotation), 1f, "공이 돌지 않았다");
            Assert.AreEqual(0, brush.FieldChanges);
            Assert.IsFalse(warp.Touched);
            Assert.AreEqual(0f, afterTurning);
            Assert.AreEqual(60f, player.Health);

            // 빗질 한 번 뒤: 5초가 흐른다. 그 뒤에는 돌리는 동안에도 흐른다.
            Vector3 from = Vector3.forward;
            Vector3 to = (Quaternion.AngleAxis(5f, Vector3.up) * Vector3.forward).normalized;
            brush.Stroke(from, to);
            Assert.IsTrue(warp.Touched, "빗질이 장을 바꾸지 않았다");
            player.Tick(5f);
            float afterComb = player.Elapsed;
            Assert.AreEqual(5f, afterComb, 1e-4f);
            orbit.Turn(new Vector2(40f, 15f));
            player.Tick(1f);
            float afterCombAndTurn = player.Elapsed;
            Assert.AreEqual(6f, afterCombAndTurn, 1e-4f);

            WriteLook(afterTurning, afterComb, afterCombAndTurn);
        }
        finally
        {
            PuzzleFlow.IsRunning = wasRunning;
            Object.DestroyImmediate(cameraHost);
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(settings);
        }
    }

    // 이 실행이 정말 돈 것인지 가리는 표시 파일. 첫 줄은 커밋 짧은 id 와 시각, 이어 잰 값들이다. 폴더가 없으면 건너뛴다.
    static void WriteLook(float afterTurning, float afterComb, float afterCombAndTurn)
    {
        try
        {
            const string folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1";
            if (!System.IO.Directory.Exists(folder)) return;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            System.IO.File.WriteAllLines(System.IO.Path.Combine(folder, "시간_돌리기만_look.txt"), new[]
            {
                HeadCommit() + " " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", inv),
                "돌리기만 5초 뒤 Elapsed = " + afterTurning.ToString("0.###", inv),
                "빗질 한 번 뒤 5초 Elapsed = " + afterComb.ToString("0.###", inv),
                "이어 돌리며 1초 더 Elapsed = " + afterCombAndTurn.ToString("0.###", inv),
            });
        }
        catch (System.Exception)
        {
            // 표시 파일은 없어도 시험은 그대로다.
        }
    }

    // .git 의 HEAD 를 파일로 읽는다. worktree 면 .git 이 파일(gitdir: ...)이다.
    static string HeadCommit()
    {
        string git = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), ".git");
        if (System.IO.File.Exists(git))
        {
            string line = System.IO.File.ReadAllText(git).Trim();
            if (line.StartsWith("gitdir:")) git = line.Substring(7).Trim();
        }
        string head = System.IO.File.ReadAllText(System.IO.Path.Combine(git, "HEAD")).Trim();
        if (head.StartsWith("ref:"))
        {
            string name = head.Substring(4).Trim();
            string common = git;
            string commonFile = System.IO.Path.Combine(git, "commondir");
            if (System.IO.File.Exists(commonFile))
                common = System.IO.Path.GetFullPath(System.IO.Path.Combine(git, System.IO.File.ReadAllText(commonFile).Trim()));
            string refFile = System.IO.Path.Combine(common, name);
            if (!System.IO.File.Exists(refFile)) return name;
            head = System.IO.File.ReadAllText(refFile).Trim();
        }
        return head.Length > 7 ? head.Substring(0, 7) : head;
    }

    [Test]
    public void BothSettingsAssets_HoldSixtySeconds()
    {
        foreach (string path in new[]
        {
            "Assets/ScriptableObjects/HairyBall/BallCatSettings.asset",
            "Assets/ScriptableObjects/HairyBall/HairyBallSettings.asset",
        })
        {
            var asset = AssetDatabase.LoadAssetAtPath<HairyBallSettings>(path);
            Assert.IsNotNull(asset, path);
            Assert.AreEqual(60f, asset.timeLimitSeconds, path);
            Assert.IsTrue(asset.warpHealthEnabled, path);
        }
    }
}
