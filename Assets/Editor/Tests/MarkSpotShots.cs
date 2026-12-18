// order 278 temp check, branch tspot4 only, never merged.
// Rewritten from origin/tspot3 (0c04ca5) Assets/Editor/Tests/MarkSpotShots.cs of this repository: the cut share per side instead of the bands.
// The ball IS turned (OrbitCamera.SetTurn) so the mark's spot is on the far side, low (shot 1) and high (shot 2).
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
    const string Tag = "느낌표3분의1";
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

    static IEnumerator Settle()
    {
        double w0 = EditorApplication.timeSinceStartup;
        int wf = Time.frameCount;
        while (EditorApplication.timeSinceStartup - w0 < 1.5 || Time.frameCount - wf < 40)
        {
            if (EditorApplication.timeSinceStartup - w0 > 20) break;
            yield return null;
        }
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
            Append("run: commit " + Commit() + " at " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " (the ball is turned so the mark is on the far side; px from the bottom left of the screen)");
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
        OrbitCamera orbit = UnityEngine.Object.FindFirstObjectByType<OrbitCamera>();
        Append("cursor=" + (cursor != null) + " brush=" + (brush != null) + " camera=" + (cam != null) + " goal=" + (goal != null) + " orbit=" + (orbit != null && orbit.Target != null) + " Screen " + Screen.width + "x" + Screen.height);
        if (cursor != null && brush != null && cam != null && goal != null && orbit != null && orbit.Target != null)
        {
            HairyBallSettings settings = brush.Settings;
            FieldInfo f = typeof(HairyBallBrush).GetField("field", Any);
            Component sphere = f != null ? f.GetValue(brush) as Component : null;
            Transform fieldTransform = sphere != null ? sphere.transform : brush.transform;
            Append("settings: hairLength " + settings.hairLength.ToString("0.000") + " exclaimRimGap " + settings.exclaimRimGap.ToString("0.00") + " exclaimCutShare " + settings.exclaimCutShare.ToString("0.00"));

            string[] names = { "아래", "위" };
            float[] values = { 0.9f, 0.93f };
            float[] ups = { -0.85f, 0.85f };
            float[] rights = { 0.25f, -0.25f };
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
                yield return Settle();

                bool has = goal.TryGetNextMark(out Vector3 mark);
                Vector3 center = CombCursor.BallCenter(brush);
                if (has)
                {
                    // turn the ball so the mark's spot is on the far side, low or high, a little to one side
                    Vector3 v = (cam.transform.position - center).normalized;
                    Vector3 wanted = (-0.45f * v + cam.transform.up * ups[s] + cam.transform.right * rights[s]).normalized;
                    Vector3 now = fieldTransform.TransformDirection(mark.normalized).normalized;
                    orbit.SetTurn(Quaternion.FromToRotation(now, wanted) * orbit.Target.rotation);
                }
                yield return Settle();

                has = goal.TryGetNextMark(out mark);
                center = CombCursor.BallCenter(brush);
                Vector3 c3 = cam.WorldToScreenPoint(center);
                Vector2 c = new Vector2(c3.x, c3.y);
                float radius = fieldTransform.lossyScale.x;
                float rimWorld = SpikeExclaimLogic.SilhouetteRadius(radius * (1f + settings.hairLength), (cam.transform.position - center).magnitude);
                Vector3 r3 = cam.WorldToScreenPoint(center + cam.transform.right * rimWorld);
                float rim = Vector2.Distance(new Vector2(r3.x, r3.y), c);
                string line = "shot " + names[s] + ": Achievement " + goal.Achievement.ToString("0.000") + " IsCleared " + goal.IsCleared + " drags so far " + drags
                    + " | ball center px " + c.ToString("0") + " rim (with hair) radius px " + rim.ToString("0.0");
                int shown = Exclaim(out Vector2 foot, out Vector2 size, out int objects);
                SpikeExclaim one = UnityEngine.Object.FindFirstObjectByType<SpikeExclaim>();
                if (has)
                {
                    Vector3 direction = fieldTransform.TransformDirection(mark.normalized).normalized;
                    float facing = Vector3.Dot(direction, (cam.transform.position - center).normalized);
                    bool front = SpikeExclaimLogic.IsFront(direction, center, radius, cam.transform.position);
                    line += " | mark toward the camera " + facing.ToString("0.00") + (front ? " (on the side the camera sees)" : " (on the far side)");
                    if (shown > 0)
                    {
                        Vector3 spotWorld = SpikeExclaimLogic.MarkSpot(direction, center, radius, cam.transform.position, cam.transform.up);
                        Vector2 spot = cam.WorldToScreenPoint(spotWorld);
                        Vector2 was = SpikeExclaimLogic.MarkFoot(front, spot, c, rim, size.y, settings.exclaimRimGap);
                        line += " | spot outside the rim (before pulling): bottom center px " + was.ToString("0") + " corners x " + (was.x - size.x * 0.5f).ToString("0") + ".." + (was.x + size.x * 0.5f).ToString("0") + " y " + was.y.ToString("0") + ".." + (was.y + size.y).ToString("0");
                        float x0 = foot.x - size.x * 0.5f, x1 = foot.x + size.x * 0.5f, y0 = foot.y, y1 = foot.y + size.y;
                        line += " | shown image size " + size.ToString("0") + " corners px (" + x0.ToString("0") + "," + y0.ToString("0") + ") (" + x1.ToString("0") + "," + y0.ToString("0") + ") (" + x0.ToString("0") + "," + y1.ToString("0") + ") (" + x1.ToString("0") + "," + y1.ToString("0") + ")";
                        float cutLeft = Mathf.Clamp01(-x0 / size.x), cutRight = Mathf.Clamp01((x1 - Screen.width) / size.x), cutBottom = Mathf.Clamp01(-y0 / size.y), cutTop = Mathf.Clamp01((y1 - Screen.height) / size.y);
                        line += " | image rect px x " + x0.ToString("0.0") + ".." + x1.ToString("0.0") + " y " + y0.ToString("0.0") + ".." + y1.ToString("0.0")
                            + " | cut off outside the screen: left " + cutLeft.ToString("0.000") + " right " + cutRight.ToString("0.000") + " bottom " + cutBottom.ToString("0.000") + " top " + cutTop.ToString("0.000")
                            + " | seen: width " + (1f - cutLeft - cutRight).ToString("0.000") + " height " + (1f - cutBottom - cutTop).ToString("0.000");
                        Vector2 before = was + new Vector2(0f, size.y * 0.5f) - c;
                        Vector2 after = foot + new Vector2(0f, size.y * 0.5f) - c;
                        line += " | direction from the ball center: before " + (Mathf.Atan2(before.y, before.x) * Mathf.Rad2Deg).ToString("0.0") + " deg, shown " + (Mathf.Atan2(after.y, after.x) * Mathf.Rad2Deg).ToString("0.0") + " deg, apart " + Vector2.Angle(before, after).ToString("0.0") + " deg"
                            + " | middle from center: before " + before.magnitude.ToString("0.0") + " px, shown " + after.magnitude.ToString("0.0") + " px | AtRim " + (one != null && one.AtRim);
                    }
                }
                else line += " | mark none";
                line += " | SpikeExclaim objects " + objects + " shown images " + shown;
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
