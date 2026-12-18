// order 278 temp check, branch ttimer only, never merged.
// The way of shooting and combing follows origin/tspot (efa41aa) Assets/Editor/Tests/MarkSpotShots.cs of this repository.
// comment only, to make the check editor compile again (1).
// call: unity-test <worktree> EditMode TimerShots TestName (as the first call after a new commit's compile)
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

public class TimerShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "시간제한";
    const string ScenePath = "Assets/Scenes/BallCatSandbox.unity";

    static string Report => Folder + Tag + "_look.txt";
    static string Shot(string name) => Folder + Tag + "_" + name + ".png";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    // The commit the check worktree holds, read from its .git (a folder, or a file naming the git folder).
    static string Head()
    {
        try
        {
            string git = Path.Combine(Path.GetDirectoryName(Application.dataPath), ".git");
            string dir = git;
            if (File.Exists(git))
            {
                string text = File.ReadAllText(git).Trim();
                if (text.StartsWith("gitdir:")) dir = text.Substring(7).Trim();
                if (!Path.IsPathRooted(dir)) dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), dir);
            }
            string head = File.ReadAllText(Path.Combine(dir, "HEAD")).Trim();
            return head.Length >= 7 && !head.StartsWith("ref:") ? head.Substring(0, 7) : head;
        }
        catch (Exception e) { return "HEAD not read: " + e.Message; }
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
        Vector3 tail = goal.TailDirection.normalized;
        Vector3 a = from.normalized;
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
        goal.Recount();
    }

    static string Scene(string name, PlayerHealth health)
    {
        GameObject bar = GameObject.Find("PlayerHealthBar");
        string fillText = "no bar";
        string label = "no label";
        if (bar != null)
        {
            Transform fill = bar.transform.Find("Back/Inner/Fill");
            fillText = fill is RectTransform rect ? rect.anchorMax.x.ToString("0.000") : "no fill";
            Transform labelAt = bar.transform.Find("Label");
            if (labelAt != null)
            {
                foreach (Component c in labelAt.GetComponents<Component>())
                {
                    if (c == null) continue;
                    PropertyInfo p = c.GetType().GetProperty("text");
                    if (p != null && p.PropertyType == typeof(string)) { label = "'" + (string)p.GetValue(c) + "' (" + c.GetType().Name + ")"; break; }
                }
            }
        }
        return name + ": Elapsed " + health.Elapsed.ToString("0.00") + " | Health(남은 시간) " + health.Health.ToString("0.00") + " | Fraction " + health.Fraction.ToString("0.000")
            + " | 막대 채움 비율 " + fillText + " | 막대 켜짐 " + (bar != null && bar.activeInHierarchy) + " | 글자 " + label + " | IsDead " + health.IsDead + " HasFailed " + health.HasFailed;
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
        PlayerHealth health = UnityEngine.Object.FindFirstObjectByType<PlayerHealth>();
        Append("cursor=" + (cursor != null) + " brush=" + (brush != null) + " goal=" + (goal != null) + " health=" + (health != null) + " Screen " + Screen.width + "x" + Screen.height);
        if (brush != null && goal != null && health != null)
        {
            HairyBallSettings settings = brush.Settings;
            Append("settings " + settings.name + " timeLimitSeconds " + settings.timeLimitSeconds + " warpHealthEnabled " + settings.warpHealthEnabled);
            Append(Scene("before combing", health));
            int drags = 0;
            for (int i = 0; i < 4 && goal.TryGetNextMark(out Vector3 at); i++)
            {
                DragToTail(brush, goal, settings, at);
                drags++;
                yield return NextFrame();
            }
            Append("combed " + drags + " drags: Achievement " + goal.Achievement.ToString("0.000") + " IsCleared " + goal.IsCleared);
            Append(Scene("after combing (the game's own clock since the first stroke)", health));

            string[] names = { "20초", "55초" };
            float[] steps = { 20f, 35f };
            for (int s = 0; s < names.Length; s++)
            {
                health.Step(steps[s], true, false);
                yield return NextFrame();
                yield return NextFrame();
                if (File.Exists(Shot(names[s]))) File.Delete(Shot(names[s]));
                ScreenCapture.CaptureScreenshot(Shot(names[s]));
                Append(Scene(names[s] + " (Step " + steps[s].ToString("0") + " given)", health));
                for (int w = 0; w < 300 && !File.Exists(Shot(names[s])); w++) yield return null;
                Append("shot " + names[s] + ": exists " + File.Exists(Shot(names[s])) + " frame " + Time.frameCount + " Screen " + Screen.width + "x" + Screen.height + " Achievement " + goal.Achievement.ToString("0.000"));
                for (int w = 0; w < 4; w++) yield return null;
            }
        }
        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
    }
}
