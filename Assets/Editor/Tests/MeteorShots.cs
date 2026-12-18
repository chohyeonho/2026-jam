// order 290 temp check, branch tmeteor only, never merged.
// The way of shooting follows origin/tspot3 Assets/Editor/Tests/MarkSpotShots.cs and tgrow's CatGrowShots.cs of this repository.
// call: unity-test <worktree> EditMode MeteorShots TestName
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using BeforeJam.HairyBall;
using BeforeJam.HairyBall.Comb;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class MeteorShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "별똥별5";
    const string ScenePath = "Assets/Scenes/BallCatSandbox.unity";
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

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

    // One drag as the bot's: from the mark's spot along the great circle toward the tail, 30 degrees, in steps of half the brush radius.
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
        Append("brush=" + (brush != null) + " camera=" + (cam != null) + " goal=" + (goal != null) + " meteor=" + (meteor != null) + " Screen " + Screen.width + "x" + Screen.height);
        if (brush != null && cam != null && goal != null && meteor != null)
        {
            HairyBallSettings settings = brush.Settings;
            float interval = settings.meteorIntervalSeconds;
            settings.meteorIntervalSeconds = 99999f; // only the one this check launches falls; put back below
            Append("settings " + settings.name + ": meteorEnabled " + settings.meteorEnabled + " interval " + interval + " flight " + settings.meteorFlightSeconds + " radius " + settings.meteorRadius
                + " strength " + settings.meteorStrength + " bumpHeight " + settings.meteorBumpHeight + " bumpSeconds " + settings.meteorBumpSeconds
                + " effect " + (settings.meteorEffect != null ? settings.meteorEffect.name : "none") + " boom " + (settings.meteorBoomEffect != null ? settings.meteorBoomEffect.name : "none"));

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
            float before = goal.Progress;
            Append("before: drags " + drags + " progress " + (before * 100f).ToString("0.0") + "% raw " + goal.RawAchievement.ToString("0.000") + " cleared " + goal.IsCleared + " fallen " + meteor.Fallen);

            // a spot on the side the camera sees: where the ray through a point a little right of and above the screen's middle meets the ball
            FieldInfo f = typeof(HairyBallBrush).GetField("field", Any);
            Component sphere = f != null ? f.GetValue(brush) as Component : null;
            Transform fieldTransform = sphere != null ? sphere.transform : brush.transform;
            Vector3 centerScreen = cam.WorldToScreenPoint(CombCursor.BallCenter(brush));
            float radiusPx = CombCursor.BallScreenDiameter(brush) * 0.5f;
            Vector2 at = new Vector2(centerScreen.x + radiusPx * 0.3f, centerScreen.y + radiusPx * 0.35f);
            Vector3 spot;
            Ray ray = cam.ScreenPointToRay(new Vector3(at.x, at.y, 0f));
            if (Physics.Raycast(ray, out RaycastHit hit, 100f)) spot = fieldTransform.InverseTransformPoint(hit.point).normalized;
            else spot = fieldTransform.InverseTransformDirection((cam.transform.position - CombCursor.BallCenter(brush)).normalized).normalized;
            Append("spot (ball local) " + spot.ToString("0.000") + " at screen px " + at.ToString("0") + " ball center px " + new Vector2(centerScreen.x, centerScreen.y).ToString("0") + " radius px " + radiusPx.ToString("0"));

            // comb the fur around the spot toward the tail first, so the meteor falls on combed fur
            Vector3 tailDir = goal.TailDirection.normalized;
            Vector3 combAxis = Vector3.Cross(spot, tailDir);
            int extra = 0;
            if (combAxis.sqrMagnitude > 1e-8f)
            {
                combAxis.Normalize();
                Vector3 backSpot = (Quaternion.AngleAxis(-18f, combAxis) * spot).normalized;
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int s = -2; s <= 2; s++)
                    {
                        DragToTail(brush, goal, settings, (Quaternion.AngleAxis(s * 9f, tailDir) * backSpot).normalized);
                        extra++;
                        yield return NextFrame();
                    }
                }
            }
            for (int w = 0; w < 40; w++) yield return NextFrame();
            before = goal.Progress;
            Vector3 impactScreen = cam.WorldToScreenPoint(CombCursor.BallWorldPoint(brush, spot));
            Append("before the meteor: " + extra + " more drags around the spot, progress " + (before * 100f).ToString("0.0") + "% raw " + goal.RawAchievement.ToString("0.000"));
            Append("impact spot on screen: x " + impactScreen.x.ToString("0") + " from left, y " + (Screen.height - impactScreen.y).ToString("0") + " from top (picture coordinates), of " + Screen.width + "x" + Screen.height);

            meteor.Launch(spot);
            float launched = Time.time;
            int lf = Time.frameCount;
            while (meteor.IsFlying && Time.time - launched < settings.meteorFlightSeconds * 0.5f && Time.frameCount - lf < 2000) yield return null;
            yield return Take("1날아옴", "flying " + meteor.IsFlying + " since launch " + (Time.time - launched).ToString("0.000") + "s");

            lf = Time.frameCount;
            while (meteor.IsFlying && Time.frameCount - lf < 4000) yield return null;
            float landed = Time.time;
            // three shots of the boom, with game time slowed so each is taken at the asked time after landing
            float timeScale = Time.timeScale;
            Time.timeScale = 0.05f;
            FieldInfo boomField = typeof(MeteorTangle).GetField("boom", Any);
            string[] boomNames = { "2쾅a", "2쾅b", "2쾅c" };
            float[] boomTimes = { 0.05f, 0.12f, 0.2f };
            for (int s = 0; s < boomNames.Length; s++)
            {
                lf = Time.frameCount;
                while (Time.time - landed < boomTimes[s] && Time.frameCount - lf < 6000) yield return null;
                var player = boomField != null ? boomField.GetValue(meteor) as Jam.Core.Effects.PixelFxPlayer : null;
                string fx = "no boom player";
                if (player != null)
                {
                    Vector3 px = cam.WorldToScreenPoint(player.transform.position);
                    fx = "boom playing " + player.IsPlaying + " frame " + player.Frame + " playback " + player.PlaybackTime.ToString("0.000") + "s sprite " + (player.Renderer.sprite != null ? player.Renderer.sprite.name : "none")
                        + " enabled " + player.Renderer.enabled + " scale " + player.transform.localScale.x.ToString("0.0000") + " intensity " + player.Intensity + " color " + player.Renderer.color
                        + " pivot on screen x " + px.x.ToString("0") + " y from top " + (Screen.height - px.y).ToString("0") + " depth " + px.z.ToString("0.00");
                }
                yield return Take(boomNames[s], "fallen " + meteor.Fallen + " bumping " + meteor.IsBumping + " since landing " + (Time.time - landed).ToString("0.000") + "s | " + fx);
            }
            Time.timeScale = timeScale;

            lf = Time.frameCount;
            while (Time.time - landed < Mathf.Max(settings.meteorBumpSeconds * 0.5f, 0.3f) && Time.frameCount - lf < 2000) yield return null;
            yield return Take("3뽈록", "bumping " + meteor.IsBumping + " since landing " + (Time.time - landed).ToString("0.000") + "s progress " + (goal.Progress * 100f).ToString("0.0") + "%");

            for (int w = 0; w < 60; w++) yield return NextFrame();
            Append("after: progress " + (goal.Progress * 100f).ToString("0.0") + "% raw " + goal.RawAchievement.ToString("0.000") + " (before " + (before * 100f).ToString("0.0") + "%, down by " + ((before - goal.Progress) * 100f).ToString("0.0") + " points) bumping " + meteor.IsBumping + " fallen " + meteor.Fallen);
            settings.meteorIntervalSeconds = interval;
        }
        Append("Error and Exception logs: " + errors);
        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
    }
}
