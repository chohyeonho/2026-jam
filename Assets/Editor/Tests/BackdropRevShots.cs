// order 290 temp check, branch tbackrev only, never merged.
// The way of shooting follows CatGrowShots (branch tgrow) of this repository.
// call: unity-test <worktree> EditMode BackdropRevShots TestName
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

public class BackdropRevShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "배경거꾸로";
    const string ScenePath = "Assets/Scenes/BallCatSandbox.unity";
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    static string Report => Folder + Tag + "_look.txt";
    static string Shot(string name) => Folder + Tag + "_" + name + ".png";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static string Head()
    {
        try
        {
            var info = new System.Diagnostics.ProcessStartInfo("git", "rev-parse --short HEAD")
            {
                WorkingDirectory = Directory.GetCurrentDirectory(),
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using (var p = System.Diagnostics.Process.Start(info))
            {
                string s = p.StandardOutput.ReadToEnd().Trim();
                p.WaitForExit(5000);
                return s;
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

    static void SetProgress(HairyBallGoal goal, float v)
    {
        PropertyInfo p = typeof(HairyBallGoal).GetProperty("Progress", Any);
        MethodInfo set = p != null ? p.GetSetMethod(true) : null;
        if (set != null) set.Invoke(goal, new object[] { v });
        try
        {
            FieldInfo e = typeof(HairyBallGoal).GetField("ProgressChanged", Any);
            Action<float> d = e != null ? e.GetValue(goal) as Action<float> : null;
            if (d != null) d(v);
        }
        catch (Exception) { }
    }

    [UnityTest]
    public IEnumerator Shots()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
            Append("commit " + Head() + " at " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Append("opened " + SceneManager.GetActiveScene().path);
        }
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Append("in play: isPlaying=" + EditorApplication.isPlaying + " active scene " + SceneManager.GetActiveScene().name);
        double t0 = EditorApplication.timeSinceStartup;
        int f0 = Time.frameCount;
        while (EditorApplication.timeSinceStartup - t0 < 1 || Time.frameCount - f0 < 15)
        {
            if (EditorApplication.timeSinceStartup - t0 > 60) { Append("frames do not advance: " + (Time.frameCount - f0)); break; }
            yield return null;
        }

        CombCursor cursor = UnityEngine.Object.FindFirstObjectByType<CombCursor>();
        HairyBallBrush brush = cursor != null ? cursor.Brush : null;
        HairyBallGoal goal = UnityEngine.Object.FindFirstObjectByType<HairyBallGoal>();
        BallBackdropWarp warp = UnityEngine.Object.FindFirstObjectByType<BallBackdropWarp>();
        Append("cursor=" + (cursor != null) + " brush=" + (brush != null) + " goal=" + (goal != null) + " backdrop warp=" + (warp != null) + " Screen " + Screen.width + "x" + Screen.height);
        if (goal != null && warp != null)
        {
            HairyBallSettings settings = brush != null ? brush.Settings : null;
            if (settings != null)
                Append("settings " + settings.name + " backdropWarpEnabled " + settings.backdropWarpEnabled + " backdropTintByWarp " + settings.backdropTintByWarp
                    + " backdropTintMax " + settings.backdropTintMax.ToString("0.00") + " backdropRamp count " + (settings.backdropRamp != null ? settings.backdropRamp.Length : -1));
            Append("as the scene starts: Achievement " + goal.Achievement.ToString("0.000") + " backdrop Level " + warp.Level.ToString("0.000"));
            Vector2 comb = new Vector2(Mathf.Round(Screen.width * 0.88f), Mathf.Round(Screen.height * 0.20f));

            string[] names = { "0", "50", "100" };
            float[] values = { 0f, 0.5f, 1f };
            for (int s = 0; s < names.Length; s++)
            {
                float want = BackdropWarpLogic.ReverseLevel(values[s]);
                for (int pass = 0; pass < 2; pass++)
                {
                    double from = EditorApplication.timeSinceStartup;
                    for (int i = 0; i < 600 && (i < 12 || (Mathf.Abs(warp.Level - want) > 0.01f && EditorApplication.timeSinceStartup - from < 3)); i++)
                    {
                        SetProgress(goal, values[s]);
                        if (cursor != null) cursor.PlaceForCheck(comb, Vector2.zero);
                        yield return NextFrame();
                    }
                    if (Mathf.Abs(warp.Level - want) <= 0.01f) break;
                    Append(names[s] + ": backdrop Level " + warp.Level.ToString("0.000") + " is not " + want.ToString("0.000") + " (Achievement " + goal.Achievement.ToString("0.000")
                        + "; the goal counts again each frame), so the goal component is turned off and the value set again");
                    goal.enabled = false;
                }
                SetProgress(goal, values[s]);
                yield return NextFrame();

                Append("shot " + names[s] + ": progress set " + values[s].ToString("0.00") + " Achievement " + goal.Achievement.ToString("0.000") + " IsCleared " + goal.IsCleared
                    + " | warp value (backdrop Level) " + warp.Level.ToString("0.000") + " expected " + want.ToString("0.000")
                    + " | push strength (sqrt) " + BackdropWarpLogic.Strength(warp.Level).ToString("0.000")
                    + " | colour mix (" + BallBackdropWarp.TintProperty + ") " + Shader.GetGlobalFloat(BallBackdropWarp.TintProperty).ToString("0.000"));

                if (File.Exists(Shot(names[s]))) File.Delete(Shot(names[s]));
                ScreenCapture.CaptureScreenshot(Shot(names[s]));
                for (int w = 0; w < 300 && !File.Exists(Shot(names[s])); w++) yield return null;
                Append("shot " + names[s] + ": exists " + File.Exists(Shot(names[s])) + " frame " + Time.frameCount + " Screen " + Screen.width + "x" + Screen.height);
                for (int w = 0; w < 4; w++) yield return null;
            }
        }
        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
    }
}
