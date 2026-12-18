// order 290 temp check, branch tfur only, never merged.
// The way of shooting follows origin/tmeteor4 Assets/Editor/Tests/MeteorShots.cs of this repository.
// call: unity-test <worktree> EditMode FurShots TestName
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class FurShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "털색";
    const string ScenePath = "Assets/Scenes/BallCatSandbox.unity";
    const string AssetPath = "Assets/ScriptableObjects/HairyBall/BallCatSettings.asset";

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

    static IEnumerator Take(string name, string what)
    {
        if (File.Exists(Shot(name))) File.Delete(Shot(name));
        ScreenCapture.CaptureScreenshot(Shot(name));
        Append("shot " + name + " asked at frame " + Time.frameCount + " | " + what);
        for (int w = 0; w < 300 && !File.Exists(Shot(name)); w++) yield return null;
        Append("shot " + name + ": exists " + File.Exists(Shot(name)) + " Screen " + Screen.width + "x" + Screen.height);
    }

    // Sets the two colour split on the asset in memory (never saved) and on every copy of it that lives now.
    static string SetSplit(bool on)
    {
        string said = "";
        HairyBallSettings asset = AssetDatabase.LoadAssetAtPath<HairyBallSettings>(AssetPath);
        if (asset != null) { asset.furSplit = on; said += "asset "; }
        foreach (HairyBallSettings s in Resources.FindObjectsOfTypeAll<HairyBallSettings>())
        {
            if (s == null || !s.name.Contains("BallCat")) continue;
            s.furSplit = on;
            said += "[" + s.name + "] ";
        }
        return "furSplit=" + on + " on " + said;
    }

    static void QuietMeteor()
    {
        FieldInfo f = typeof(HairyBallSettings).GetField("meteorIntervalSeconds");
        if (f == null) return;
        foreach (HairyBallSettings s in Resources.FindObjectsOfTypeAll<HairyBallSettings>())
            if (s != null && s.name.Contains("BallCat") && !EditorUtility.IsPersistent(s)) f.SetValue(s, 99999f);
    }

    static IEnumerator Settle()
    {
        double t0 = EditorApplication.timeSinceStartup;
        int f0 = Time.frameCount;
        while (EditorApplication.timeSinceStartup - t0 < 1 || Time.frameCount - f0 < 40)
        {
            if (EditorApplication.timeSinceStartup - t0 > 60) { Append("frames do not advance: " + (Time.frameCount - f0)); break; }
            yield return null;
        }
    }

    IEnumerator Run(bool split, bool first)
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            if (first)
            {
                try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
                Append("run: commit " + Commit() + " at " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                Append("cause: BallCatSettings.asset furSplit 1, a two colour split fixed to the ball (below local y -0.12 the fur uses the ramp 3 colours darker); the fix sets furSplit 0");
            }
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Append((split ? "BEFORE" : "AFTER") + ": opened " + SceneManager.GetActiveScene().path + " | edit mode " + SetSplit(split));
        }
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        errors = 0;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        Append("in play: isPlaying=" + EditorApplication.isPlaying + " | " + SetSplit(split));
        QuietMeteor();
        yield return Settle();

        OrbitCamera orbit = UnityEngine.Object.FindFirstObjectByType<OrbitCamera>();
        Append("orbit=" + (orbit != null) + " target=" + (orbit != null && orbit.Target != null));
        if (orbit != null && orbit.Target != null)
        {
            Quaternion start = orbit.Target.rotation;
            Vector3 forward = orbit.transform.forward;
            Vector3 right = orbit.transform.right;
            // ears down: the ball rolled half a turn around the line of sight, as in his picture
            orbit.SetTurn(Quaternion.AngleAxis(180f, forward) * start);
            for (int w = 0; w < 30; w++) yield return NextFrame();
            yield return Take(split ? "앞" : "뒤", "ears down (roll 180 around the line of sight), furSplit " + split);
            if (!split)
            {
                for (int i = 0; i < 4; i++)
                {
                    int degrees = i * 90;
                    // turned around the screen's horizontal axis: front, top, back, bottom of the ball
                    orbit.SetTurn(Quaternion.AngleAxis(degrees, right) * start);
                    for (int w = 0; w < 30; w++) yield return NextFrame();
                    yield return Take("돌림_" + degrees, "turned " + degrees + " degrees around the screen's horizontal axis from the start pose, furSplit false");
                }
            }
            orbit.SetTurn(start);
        }
        Append("Error and Exception logs: " + errors);
        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying + " | " + SetSplit(false));
    }

    [UnityTest]
    public IEnumerator A_Before() { IEnumerator e = Run(true, true); while (e.MoveNext()) yield return e.Current; }

    [UnityTest]
    public IEnumerator B_After() { IEnumerator e = Run(false, false); while (e.MoveNext()) yield return e.Current; }
}
