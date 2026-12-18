// order 290 temp check, branch tdrowsy only, never merged.
// The way of shooting follows origin/tmface Assets/Editor/Tests/MeteorFaceShots.cs of this repository.
// call: unity-test <worktree> EditMode CombDrowsyShots TestName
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
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class CombDrowsyShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "빗질_나른";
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

    static string Face(BallFaceLayer layer, HairyBallBrush brush)
    {
        if (layer == null) return "face layer none";
        return "face: " + (layer.IsDrowsy ? "drowsy eyes" : "normal eyes") + " | brush.IsCombing " + brush.IsCombing
            + " since comb " + layer.SinceComb.ToString("0.000") + "s cat face " + layer.IsCatFace;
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
        BallFaceLayer layer = UnityEngine.Object.FindFirstObjectByType<BallFaceLayer>();
        Append("brush=" + (brush != null) + " camera=" + (cam != null) + " face layer=" + (layer != null) + " Screen " + Screen.width + "x" + Screen.height);
        if (brush != null && cam != null && layer != null)
        {
            HairyBallSettings settings = brush.Settings;
            Append("settings " + settings.name + ": combFaceHoldSeconds " + settings.combFaceHoldSeconds);
            Transform ball = brush.transform;
            Vector3 faceWorld = ball.rotation * BallFaceLogic.FaceDirection;
            Append("angle between the face and the camera: " + Vector3.Angle(faceWorld, cam.transform.position - CombCursor.BallCenter(brush)).ToString("0.0") + " degrees");
            Append("before combing | " + Face(layer, brush));

            // No mouse can be held here, so the brush is told it combs: with no mouse device its Update returns early and leaves
            // its private 'dragging' (what IsCombing reads) as this check set it. The face layer reads brush.IsCombing as in play.
            Mouse mouse = Mouse.current;
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            FieldInfo dragging = typeof(HairyBallBrush).GetField("dragging", BindingFlags.NonPublic | BindingFlags.Instance);
            Append("mouse device removed for the check: " + (mouse != null) + ", dragging field found: " + (dragging != null));
            if (dragging != null)
            {
                dragging.SetValue(brush, true);
                for (int w = 0; w < 20; w++) yield return NextFrame();
                yield return Take("", "combing (left drag held on the ball) | " + Face(layer, brush));

                dragging.SetValue(brush, false);
                float stopped = Time.time;
                int lf = Time.frameCount;
                while (Time.time - stopped < 0.15f && Time.frameCount - lf < 2000) yield return null;
                Append("since release " + (Time.time - stopped).ToString("0.000") + "s | " + Face(layer, brush));
                while (Time.time - stopped < 1f && Time.frameCount - lf < 4000) yield return null;
                yield return Take("_뒤", "since release " + (Time.time - stopped).ToString("0.000") + "s | " + Face(layer, brush));
            }
            if (mouse != null) InputSystem.AddDevice(mouse);
        }
        Append("Error and Exception logs: " + errors);
        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
    }
}
