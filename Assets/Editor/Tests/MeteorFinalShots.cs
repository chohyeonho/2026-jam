// order 290 temp check, branch tmeteor6 only, never merged.
// The way of shooting follows origin/tsparkle2 Assets/Editor/Tests/MeteorShots.cs of this repository.
// call: unity-test <worktree> EditMode MeteorFinalShots TestName
using System;
using System.Collections;
using System.IO;
using BeforeJam.HairyBall;
using BeforeJam.HairyBall.Comb;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class MeteorFinalShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "별똥별";
    const string ScenePath = "Assets/Scenes/BallCatSandbox.unity";

    static string Report => Folder + Tag + "_look.txt";
    static string Shot(string name) => Folder + Tag + "_" + name + ".png";
    static int errors;

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static void OnLog(string condition, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        errors++;
        if (errors <= 20) Append(type + ": " + condition);
    }

    static string Commit()
    {
        try
        {
            var info = new System.Diagnostics.ProcessStartInfo("git", "rev-parse --short HEAD")
            {
                WorkingDirectory = Path.GetDirectoryName(Application.dataPath),
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using (var p = System.Diagnostics.Process.Start(info))
            {
                string text = p.StandardOutput.ReadToEnd().Trim();
                p.WaitForExit(5000);
                return text;
            }
        }
        catch (Exception e) { return "? (" + e.Message + ")"; }
    }

    static IEnumerator NextFrame()
    {
        int frame = Time.frameCount;
        double from = EditorApplication.timeSinceStartup;
        do { yield return null; } while (Time.frameCount == frame && EditorApplication.timeSinceStartup - from < 2);
    }

    static void DragToTail(HairyBallBrush brush, HairyBallGoal goal, HairyBallSettings settings, Vector3 from)
    {
        Vector3 a = from.normalized;
        Vector3 tail = goal.TailDirection.normalized;
        float theta = Vector3.Angle(a, tail);
        float go = Mathf.Min(30f, Mathf.Max(0f, theta - 2f));
        Vector3 axis = Vector3.Cross(a, tail);
        if (axis.sqrMagnitude < 1e-10f || go <= 0f) return;
        Vector3 b = (Quaternion.AngleAxis(go, axis.normalized) * a).normalized;
        float angle = go * Mathf.Deg2Rad;
        int steps = Mathf.Max(1, Mathf.CeilToInt(angle / Mathf.Max(settings.brushRadius * 0.5f, 1e-3f)));
        Vector3 previous = a;
        for (int i = 1; i <= steps; i++)
        {
            Vector3 current = Vector3.Slerp(a, b, i / (float)steps).normalized;
            brush.Stroke(previous, current);
            previous = current;
        }
    }

    static IEnumerator Take(string name, string what)
    {
        if (File.Exists(Shot(name))) File.Delete(Shot(name));
        ScreenCapture.CaptureScreenshot(Shot(name));
        Append("shot " + name + " asked at frame " + Time.frameCount + " time " + Time.time.ToString("0.000") + " | " + what);
        for (int w = 0; w < 300 && !File.Exists(Shot(name)); w++) yield return null;
        Append("shot " + name + ": exists " + File.Exists(Shot(name)) + " frame " + Time.frameCount + " Screen " + Screen.width + "x" + Screen.height);
    }

    // time stands still while the picture is written, so the moment shot is the moment asked
    static IEnumerator TakeFrozen(string name, string what)
    {
        float scale = Time.timeScale;
        Time.timeScale = 0f;
        yield return Take(name, what);
        Time.timeScale = scale;
    }

    static string State(HairyBallGoal goal, MeteorTangle meteor, BallFaceLayer face, float landed)
    {
        return "progress " + (goal.Progress * 100f).ToString("0.0") + "% | face startled " + (face != null ? face.IsStartled + " (left " + face.StartledRemaining.ToString("0.00") + "s)" : "no face")
            + " | flying " + meteor.IsFlying + " popping " + meteor.IsPopping + " bumping " + meteor.IsBumping + " fallen " + meteor.Fallen
            + (landed >= 0f ? " | since landing " + (Time.time - landed).ToString("0.000") + "s" : "");
    }

    [UnityTest]
    public IEnumerator Shots()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
            Append("run: commit " + Commit() + " at " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Append("opened " + SceneManager.GetActiveScene().path);
        }
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        errors = 0;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        Append("in play: isPlaying=" + EditorApplication.isPlaying + " active scene " + SceneManager.GetActiveScene().name);
        double t0 = EditorApplication.timeSinceStartup;
        int f0 = Time.frameCount;
        while (EditorApplication.timeSinceStartup - t0 < 1 || Time.frameCount - f0 < 40)
        {
            if (EditorApplication.timeSinceStartup - t0 > 60) { Append("frames do not advance: " + (Time.frameCount - f0)); break; }
            yield return null;
        }

        CombCursor cursor = UnityEngine.Object.FindFirstObjectByType<CombCursor>();
        HairyBallBrush brush = cursor != null ? cursor.Brush : UnityEngine.Object.FindFirstObjectByType<HairyBallBrush>();
        Camera cam = brush != null ? CombCursor.ViewCamera(brush) : null;
        HairyBallGoal goal = UnityEngine.Object.FindFirstObjectByType<HairyBallGoal>();
        MeteorTangle meteor = UnityEngine.Object.FindFirstObjectByType<MeteorTangle>();
        BallFaceLayer face = UnityEngine.Object.FindFirstObjectByType<BallFaceLayer>();
        Append("brush=" + (brush != null) + " camera=" + (cam != null) + " goal=" + (goal != null) + " meteor=" + (meteor != null) + " face=" + (face != null) + " Screen " + Screen.width + "x" + Screen.height);
        if (brush != null && cam != null && goal != null && meteor != null && face != null)
        {
            HairyBallSettings settings = brush.Settings;
            float interval = settings.meteorIntervalSeconds;
            settings.meteorIntervalSeconds = 99999f; // only the one this check launches falls; put back below
            Append("settings " + settings.name + ": flight " + settings.meteorFlightSeconds + " radius " + settings.meteorRadius + " strength " + settings.meteorStrength
                + " sparkleSize " + settings.meteorSparkleSize + " dust " + settings.meteorDustCount + " popSize " + settings.meteorPopSize + " popStars " + settings.meteorPopStars
                + " popSpread " + settings.meteorPopSpread + " popSeconds " + settings.meteorPopSeconds + " faceStyle " + settings.meteorFaceStyle + " faceSeconds " + settings.meteorFaceSeconds);

            int drags = 0;
            int guard = 0;
            while (goal.Progress < 0.5f && !goal.IsCleared && guard < 600 && goal.TryGetNextMark(out Vector3 mark))
            {
                DragToTail(brush, goal, settings, mark);
                drags++;
                guard++;
                yield return NextFrame();
            }
            for (int w = 0; w < 40; w++) yield return NextFrame();

            // a spot beside the face: the face's middle turned 50 degrees about an axis in the screen plane, so it lands to the side of and a little above the face
            Vector3 center = CombCursor.BallCenter(brush);
            Vector3 toCam = (cam.transform.position - center).normalized;
            Vector3 faceWorld = toCam;
            bool zone = face.TryZone(out Vector3 zoneCenter, out float zoneRadius);
            if (zone && zoneCenter.sqrMagnitude > 1e-8f) faceWorld = zoneCenter.normalized;
            Vector3 turnAxis = (cam.transform.up - cam.transform.right * 0.6f).normalized;
            Vector3 spotWorld = (Quaternion.AngleAxis(50f, turnAxis) * faceWorld).normalized;
            if (Vector3.Dot(spotWorld, toCam) < 0.3f) spotWorld = (Quaternion.AngleAxis(-50f, turnAxis) * faceWorld).normalized;
            Vector3 probe = CombCursor.BallWorldPoint(brush, Vector3.up) - center;
            Vector3 probeX = CombCursor.BallWorldPoint(brush, Vector3.right) - center;
            Vector3 probeZ = CombCursor.BallWorldPoint(brush, Vector3.forward) - center;
            // ball local direction whose world point lies along spotWorld (BallWorldPoint is the ball's rotation and scale, so its three axes give the way back)
            Vector3 spot = new Vector3(Vector3.Dot(spotWorld, probeX.normalized), Vector3.Dot(spotWorld, probe.normalized), Vector3.Dot(spotWorld, probeZ.normalized)).normalized;
            Vector3 back = (CombCursor.BallWorldPoint(brush, spot) - center).normalized;
            Vector3 impactScreen = cam.WorldToScreenPoint(CombCursor.BallWorldPoint(brush, spot));
            Append("face zone " + zone + " radius " + zoneRadius.ToString("0") + " deg, face to camera angle " + Vector3.Angle(faceWorld, toCam).ToString("0") + " deg, spot from face middle " + Vector3.Angle(back, faceWorld).ToString("0") + " deg, spot to camera angle " + Vector3.Angle(back, toCam).ToString("0") + " deg");
            Append("impact spot on screen: x " + impactScreen.x.ToString("0") + " from left, y " + (Screen.height - impactScreen.y).ToString("0") + " from top (picture coordinates), of " + Screen.width + "x" + Screen.height);
            float before = goal.Progress;
            Append("before the meteor: drags " + drags + " | " + State(goal, meteor, face, -1f));

            // the ball just before the meteor, at the angle it keeps for the shot one second after landing
            yield return TakeFrozen("뭉침_전", "before launch | tangled spots " + meteor.TangledSpots + " | " + State(goal, meteor, face, -1f));

            meteor.Launch(spot);
            float launched = Time.time;
            int lf = Time.frameCount;
            while (meteor.IsFlying && Time.time - launched < settings.meteorFlightSeconds - 0.05f && Time.frameCount - lf < 4000) yield return null;
            yield return TakeFrozen("팡_1", "since launch " + (Time.time - launched).ToString("0.000") + "s of " + settings.meteorFlightSeconds + " | " + State(goal, meteor, face, -1f));

            lf = Time.frameCount;
            while (meteor.IsFlying && Time.frameCount - lf < 4000) yield return null;
            float landed = Time.time;
            lf = Time.frameCount;
            // shot on the landing frame itself: the editor steps about 0.1 s a frame here, so waiting 0.05 s would miss the 0.07 s puff
            yield return TakeFrozen("팡_2", "tangled spots " + meteor.TangledSpots + " | " + State(goal, meteor, face, landed));

            lf = Time.frameCount;
            while (Time.time - landed < 0.2f && Time.frameCount - lf < 4000) yield return null;
            yield return TakeFrozen("팡_3", State(goal, meteor, face, landed));

            lf = Time.frameCount;
            while (Time.time - landed < 1f && Time.frameCount - lf < 4000) yield return null;
            yield return TakeFrozen("뭉침_1초뒤", "tangled spots " + meteor.TangledSpots + " | " + State(goal, meteor, face, landed));

            for (int w = 0; w < 30; w++) yield return NextFrame();
            Append("after: " + State(goal, meteor, face, landed) + " | before " + (before * 100f).ToString("0.0") + "%, down by " + ((before - goal.Progress) * 100f).ToString("0.0") + " points");
            settings.meteorIntervalSeconds = interval;
        }
        Append("Error and Exception logs: " + errors);
        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
    }
}
