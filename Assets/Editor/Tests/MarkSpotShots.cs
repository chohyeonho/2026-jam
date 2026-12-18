// order 278 temp check, branch tspot2 only, never merged.
// Rewritten from origin/tspot (efa41aa) Assets/Editor/Tests/MarkSpotShots.cs of this repository.
// The ball is NOT turned: each line says whether the mark is on the side the camera sees.
// call: unity-test <worktree> EditMode MarkSpotShots TestName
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
    const string Tag = "느낌표맞춤";
    const string ScenePath = "Assets/Scenes/BallCatSandbox.unity";
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    static string Report => Folder + Tag + "_look.txt";
    static string Shot(string name) => Folder + Tag + "_" + name + ".png";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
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
                return text.Length > 0 ? text : "unknown";
            }
        }
        catch (Exception e) { return "unknown (" + e.GetType().Name + ")"; }
    }

    static IEnumerator NextFrame()
    {
        int frame = Time.frameCount;
        double from = EditorApplication.timeSinceStartup;
        do { yield return null; } while (Time.frameCount == frame && EditorApplication.timeSinceStartup - from < 2);
    }

    // one frame that lasts at least seconds
    static IEnumerator Frame(double seconds)
    {
        int frame = Time.frameCount;
        double from = EditorApplication.timeSinceStartup;
        do { yield return null; } while ((Time.frameCount == frame || EditorApplication.timeSinceStartup - from < seconds) && EditorApplication.timeSinceStartup - from < 2);
    }

    static bool End(Vector3 from, Vector3 tail, out Vector3 b)
    {
        Vector3 a = from.normalized;
        b = a;
        float theta = Vector3.Angle(a, tail);
        float go = Mathf.Min(30f, Mathf.Max(0f, theta - 2f));
        Vector3 axis = Vector3.Cross(a, tail);
        if (axis.sqrMagnitude < 1e-10f || go <= 0f) return false;
        b = (Quaternion.AngleAxis(go, axis.normalized) * a).normalized;
        return true;
    }

    // One drag as the bot's: from the mark's spot along the great circle toward the tail, 30 degrees, in steps of half the brush radius.
    static void DragToTail(HairyBallBrush brush, HairyBallGoal goal, HairyBallSettings settings, Vector3 from)
    {
        Vector3 a = from.normalized;
        if (!End(from, goal.TailDirection.normalized, out Vector3 b)) return;
        float angle = Vector3.Angle(a, b) * Mathf.Deg2Rad;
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

    // the shown exclaim image: its pivot (bottom center) on screen and its size; count of shown images
    static int Exclaim(out Vector2 foot, out Vector2 size, out int objects)
    {
        foot = Vector2.zero;
        size = Vector2.zero;
        SpikeExclaim[] exclaims = UnityEngine.Object.FindObjectsByType<SpikeExclaim>(FindObjectsSortMode.None);
        objects = exclaims.Length;
        int shown = 0;
        for (int e = 0; e < exclaims.Length; e++)
        {
            Image[] images = exclaims[e].GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                if (!images[i].enabled || !images[i].gameObject.activeInHierarchy) continue;
                shown++;
                foot = RectTransformUtility.WorldToScreenPoint(null, images[i].rectTransform.position);
                size = images[i].rectTransform.sizeDelta;
            }
        }
        return shown;
    }

    [UnityTest]
    public IEnumerator Shots()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
            Append("run: commit " + Commit() + " at " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " (the ball is not turned; px from the bottom left of the screen)");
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
            Append("settings: hairLength " + settings.hairLength.ToString("0.000") + " exclaimRimGap " + settings.exclaimRimGap.ToString("0.00"));

            string[] names = { "보이는면", "뒤쪽", "뒤쪽_커진공" };
            float[] values = { 0f, 0.6f, 0.9f };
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
                Vector3 center = CombCursor.BallCenter(brush);
                Vector3 c3 = cam.WorldToScreenPoint(center);
                Vector2 c = new Vector2(c3.x, c3.y);
                float d = CombCursor.BallScreenDiameter(brush);
                float radius = fieldTransform.lossyScale.x;
                float rimWorld = SpikeExclaimLogic.SilhouetteRadius(radius * (1f + settings.hairLength), (cam.transform.position - center).magnitude);
                Vector3 r3 = cam.WorldToScreenPoint(center + cam.transform.right * rimWorld);
                float rim = Vector2.Distance(new Vector2(r3.x, r3.y), c);
                string line = "shot " + names[s] + ": Achievement " + goal.Achievement.ToString("0.000") + " IsCleared " + goal.IsCleared + " drags so far " + drags
                    + " | mark " + (has ? "region " + goal.NextRegion + " angle from tail " + Vector3.Angle(mark, tail).ToString("0.0") + " deg" : "none")
                    + " | ball center px " + c.ToString("0") + " radius px " + (d * 0.5f).ToString("0.0") + " rim (with hair) radius px " + rim.ToString("0.0");
                int shown = Exclaim(out Vector2 foot, out Vector2 size, out int objects);
                SpikeExclaim one = UnityEngine.Object.FindFirstObjectByType<SpikeExclaim>();
                if (has)
                {
                    Vector3 world = fieldTransform.TransformPoint(mark.normalized);
                    Vector3 sp3 = cam.WorldToScreenPoint(world);
                    Vector2 sp = new Vector2(sp3.x, sp3.y);
                    Vector3 normal = (world - center).normalized;
                    float facing = Vector3.Dot(normal, (cam.transform.position - world).normalized);
                    line += " | mark's spot on the ball projects to px " + sp.ToString("0")
                        + " from center " + Vector2.Distance(sp, c).ToString("0.0") + " px"
                        + " facing " + facing.ToString("0.00") + (facing > 0f ? " (on the side the camera sees)" : " (on the far side)");
                    if (shown > 0)
                    {
                        line += " | exclaim bottom end px " + foot.ToString("0") + " size " + size.ToString("0")
                            + " | bottom end minus spot " + (foot - sp).ToString("0.0") + " = " + Vector2.Distance(foot, sp).ToString("0.0") + " px";
                        Vector2 middle = foot + new Vector2(0f, size.y * 0.5f);
                        line += " | AtRim " + (one != null && one.AtRim) + " image middle px " + middle.ToString("0") + " from center " + Vector2.Distance(middle, c).ToString("0.0")
                            + " px, from the rim " + (Vector2.Distance(middle, c) - rim).ToString("0.0") + " px (wanted " + (size.y * settings.exclaimRimGap).ToString("0.0") + " when at the rim)";
                    }
                }
                line += " | SpikeExclaim objects " + objects + " shown images " + shown;
                Append(line);

                if (File.Exists(Shot(names[s]))) File.Delete(Shot(names[s]));
                ScreenCapture.CaptureScreenshot(Shot(names[s]));
                for (int w = 0; w < 300 && !File.Exists(Shot(names[s])); w++) yield return null;
                Append("shot " + names[s] + ": exists " + File.Exists(Shot(names[s])) + " frame " + Time.frameCount + " Screen " + Screen.width + "x" + Screen.height);
                for (int w = 0; w < 4; w++) yield return null;

                // shake: after the first shot, three drags, each one Stroke path cut into 10 frames of about 0.04 s, then 12 frames with no combing
                if (s == 0)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        if (!goal.TryGetNextMark(out Vector3 from) || !End(from, goal.TailDirection.normalized, out Vector3 to)) { Append("shake drag " + (k + 1) + ": no mark"); break; }
                        Vector3 a = from.normalized;
                        Vector3 previous = a;
                        string frames = "";
                        int jumps = 0;
                        Exclaim(out Vector2 last, out Vector2 lastSize, out int _);
                        Vector2 start = last;
                        for (int i = 1; i <= 22; i++)
                        {
                            if (i <= 10)
                            {
                                Vector3 current = Vector3.Slerp(a, to, i / 10f).normalized;
                                brush.Stroke(previous, current);
                                previous = current;
                                goal.Recount();
                            }
                            yield return Frame(0.04);
                            int n = Exclaim(out Vector2 now, out Vector2 nowSize, out int _);
                            if (Vector2.Distance(now, last) > 0.5f) jumps++;
                            frames += (i == 11 ? " || after: " : " ") + (n > 0 ? now.ToString("0") : "(none)");
                            last = now;
                        }
                        Append("shake drag " + (k + 1) + ": Achievement " + goal.Achievement.ToString("0.000") + " before " + start.ToString("0") + " | frames with a move " + jumps + " of 22 | exclaim bottom end px per frame (10 while combing):" + frames);
                    }
                    drags += 3;
                }
            }
        }
        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
    }
}
