// order 290 temp check, branch tmface only, never merged.
// The way of shooting follows origin/tmeteor4 Assets/Editor/Tests/MeteorShots.cs of this repository.
// call: unity-test <worktree> EditMode MeteorFaceShots TestName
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

public class MeteorFaceShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "별똥별_엣큥";
    const string ScenePath = "Assets/Scenes/BallCatSandbox.unity";

    static string Report => Folder + Tag + "_look.txt";
    static string Shot(string name) => Folder + Tag + name + ".png";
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

    static string Face(BallFaceLayer layer, HairyBallSettings settings)
    {
        if (layer == null) return "face layer none";
        int look = MeteorFaceLogic.Look(layer.StartledRemaining, settings.meteorFaceStyle);
        return "face: " + (look == MeteorFaceLogic.Normal ? "normal" : look == MeteorFaceLogic.Squeeze ? "startled style 1 (> <)" : "startled style 2 (round eyes, small mouth)")
            + " remaining " + layer.StartledRemaining.ToString("0.000") + "s cat face " + layer.IsCatFace;
    }

    static IEnumerator Take(string name, string what)
    {
        if (File.Exists(Shot(name))) File.Delete(Shot(name));
        ScreenCapture.CaptureScreenshot(Shot(name));
        Append("shot " + Tag + name + " asked at frame " + Time.frameCount + " time " + Time.time.ToString("0.000") + " | " + what);
        for (int w = 0; w < 300 && !File.Exists(Shot(name)); w++) yield return null;
        Append("shot " + Tag + name + ": exists " + File.Exists(Shot(name)) + " frame " + Time.frameCount + " Screen " + Screen.width + "x" + Screen.height);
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
        MeteorTangle meteor = UnityEngine.Object.FindFirstObjectByType<MeteorTangle>();
        BallFaceLayer layer = UnityEngine.Object.FindFirstObjectByType<BallFaceLayer>();
        Append("brush=" + (brush != null) + " camera=" + (cam != null) + " meteor=" + (meteor != null) + " face layer=" + (layer != null) + " Screen " + Screen.width + "x" + Screen.height);
        if (brush != null && cam != null && meteor != null && layer != null)
        {
            HairyBallSettings settings = brush.Settings;
            float interval = settings.meteorIntervalSeconds;
            int style = settings.meteorFaceStyle;
            settings.meteorIntervalSeconds = 99999f; // only the ones this check launches fall; put back below
            Append("settings " + settings.name + ": meteorFaceStyle " + style + " meteorFaceSeconds " + settings.meteorFaceSeconds + " flight " + settings.meteorFlightSeconds);

            // the face looks at the camera as the scene opens; the meteor falls beside it, on the side the camera sees, to the right of the face
            Transform ball = brush.transform;
            Vector3 faceWorld = ball.rotation * BallFaceLogic.FaceDirection;
            Append("angle between the face and the camera: " + Vector3.Angle(faceWorld, cam.transform.position - CombCursor.BallCenter(brush)).ToString("0.0") + " degrees");
            Vector3 worldDir = (cam.transform.right * 0.85f + cam.transform.up * 0.1f - cam.transform.forward * 0.5f).normalized;
            Vector3 spot = ball.InverseTransformDirection(worldDir).normalized;
            Append("spot (ball local) " + spot.ToString("0.000") + ", " + Vector3.Angle(spot, BallFaceLogic.FaceDirection).ToString("0.0") + " degrees from the face's middle");

            settings.meteorFaceStyle = 1;
            for (int w = 0; w < 20; w++) yield return NextFrame();
            yield return Take("_앞", "before the meteor | " + Face(layer, settings));

            meteor.Launch(spot);
            int lf = Time.frameCount;
            while (meteor.IsFlying && Time.frameCount - lf < 4000) yield return null;
            float landed = Time.time;
            lf = Time.frameCount;
            while (Time.time - landed < 0.15f && Time.frameCount - lf < 2000) yield return null;
            yield return Take("", "style 1, since landing " + (Time.time - landed).ToString("0.000") + "s fallen " + meteor.Fallen + " | " + Face(layer, settings));

            lf = Time.frameCount;
            while (Time.time - landed < 1f && Time.frameCount - lf < 4000) yield return null;
            yield return Take("_뒤", "style 1, since landing " + (Time.time - landed).ToString("0.000") + "s | " + Face(layer, settings));

            for (int w = 0; w < 60; w++) yield return NextFrame();
            settings.meteorFaceStyle = 2;
            meteor.Launch(spot);
            lf = Time.frameCount;
            while (meteor.IsFlying && Time.frameCount - lf < 4000) yield return null;
            landed = Time.time;
            lf = Time.frameCount;
            while (Time.time - landed < 0.15f && Time.frameCount - lf < 2000) yield return null;
            yield return Take("_동그란눈", "style 2, since landing " + (Time.time - landed).ToString("0.000") + "s fallen " + meteor.Fallen + " | " + Face(layer, settings));

            lf = Time.frameCount;
            while (Time.time - landed < 1f && Time.frameCount - lf < 4000) yield return null;
            Append("after the second: since landing " + (Time.time - landed).ToString("0.000") + "s | " + Face(layer, settings));
            settings.meteorFaceStyle = style;
            settings.meteorIntervalSeconds = interval;
        }
        Append("Error and Exception logs: " + errors);
        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
    }
}
