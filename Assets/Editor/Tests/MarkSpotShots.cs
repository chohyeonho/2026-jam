// order 278 temp check, branch tspot only, never merged.
// The way of shooting follows origin/tgrow2 (6bffa69) Assets/Editor/Tests/CatGrowShots.cs of this repository.
// The combing follows TailGatherTests.RunMarkToTailBot: from HairyBallGoal.TryGetNextMark's spot 30 degrees toward the tail.
// The ball is not turned: each line says whether the mark is on the side the camera sees.
// call: unity-test <worktree> EditMode MarkSpotShots TestName (as the first call after a new commit's compile)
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
using UnityEngine.UI;

public class MarkSpotShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "느낌표자리";
    const string ScenePath = "Assets/Scenes/BallCatSandbox.unity";
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    static string Report => Folder + Tag + "_look.txt";
    static string Shot(string name) => Folder + Tag + "_" + name + ".png";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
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

    [UnityTest]
    public IEnumerator Shots()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
            Append("begin " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " (the ball is not turned)");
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
        Camera cam = brush != null ? CombCursor.ViewCamera(brush) : null;
        HairyBallGoal goal = UnityEngine.Object.FindFirstObjectByType<HairyBallGoal>();
        Append("cursor=" + (cursor != null) + " brush=" + (brush != null) + " camera=" + (cam != null) + " goal=" + (goal != null) + " Screen " + Screen.width + "x" + Screen.height);
        if (cursor != null && brush != null && cam != null && goal != null)
        {
            HairyBallSettings settings = brush.Settings;
            FieldInfo f = typeof(HairyBallBrush).GetField("field", Any);
            Component sphere = f != null ? f.GetValue(brush) as Component : null;
            Transform fieldTransform = sphere != null ? sphere.transform : brush.transform;

            string[] names = { "0", "30", "60", "90" };
            float[] values = { 0f, 0.3f, 0.6f, 0.9f };
            int drags = 0;
            for (int s = 0; s < names.Length; s++)
            {
                int guard = 0;
                while (goal.Achievement < values[s] && !goal.IsCleared && guard < 400 && goal.TryGetNextMark(out Vector3 at))
                {
                    DragToTail(brush, goal, settings, at);
                    drags++;
                    guard++;
                    if (guard % 4 == 0) yield return NextFrame();
                }
                // let the mark and the cat's size settle
                double w0 = EditorApplication.timeSinceStartup;
                int wf = Time.frameCount;
                while (EditorApplication.timeSinceStartup - w0 < 1.5 || Time.frameCount - wf < 40)
                {
                    if (EditorApplication.timeSinceStartup - w0 > 20) break;
                    yield return null;
                }

                Vector3 tail = goal.TailDirection.normalized;
                bool has = goal.TryGetNextMark(out Vector3 mark);
                Vector3 c = cam.WorldToScreenPoint(CombCursor.BallCenter(brush));
                float d = CombCursor.BallScreenDiameter(brush);
                string line = "shot " + names[s] + ": Achievement " + goal.Achievement.ToString("0.000") + " IsCleared " + goal.IsCleared + " drags so far " + drags
                    + " | mark " + (has ? "region " + goal.NextRegion + " angle from tail " + Vector3.Angle(mark, tail).ToString("0.0") + " deg" : "none")
                    + " | ball center px " + new Vector2(c.x, c.y).ToString("0") + " radius px " + (d * 0.5f).ToString("0.0");
                if (has)
                {
                    Vector3 world = fieldTransform.TransformPoint(mark.normalized);
                    Vector3 sp = cam.WorldToScreenPoint(world);
                    Vector3 normal = (world - CombCursor.BallCenter(brush)).normalized;
                    float facing = Vector3.Dot(normal, (cam.transform.position - world).normalized);
                    line += " | mark's spot on the ball projects to px " + new Vector2(sp.x, sp.y).ToString("0")
                        + " from center " + Vector2.Distance(new Vector2(sp.x, sp.y), new Vector2(c.x, c.y)).ToString("0.0") + " px"
                        + " facing " + facing.ToString("0.00") + (facing > 0f ? " (on the side the camera sees)" : " (on the far side)");
                }
                SpikeExclaim[] exclaims = UnityEngine.Object.FindObjectsByType<SpikeExclaim>(FindObjectsSortMode.None);
                int shown = 0;
                string where = "";
                for (int e = 0; e < exclaims.Length; e++)
                {
                    Image[] images = exclaims[e].GetComponentsInChildren<Image>(true);
                    for (int i = 0; i < images.Length; i++)
                    {
                        if (!images[i].enabled || !images[i].gameObject.activeInHierarchy) continue;
                        shown++;
                        Canvas canvas = images[i].canvas;
                        Camera uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                        Vector2 px = RectTransformUtility.WorldToScreenPoint(uiCam, images[i].rectTransform.position);
                        where += " [" + images[i].name + " px " + px.ToString("0") + " size " + images[i].rectTransform.sizeDelta.ToString("0")
                            + " from center " + Vector2.Distance(px, new Vector2(c.x, c.y)).ToString("0.0") + " px"
                            + " canvas " + (canvas != null ? canvas.renderMode.ToString() + " scale " + canvas.scaleFactor.ToString("0.00") : "none") + "]";
                    }
                }
                line += " | SpikeExclaim objects " + exclaims.Length + " shown images " + shown + where;
                Append(line);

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
