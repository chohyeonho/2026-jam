// order 290 temp check, branch ttailptr3 only, never merged.
// The way of shooting follows the earlier TailPtrShots / CatGrowShots of this repository; the clear follows TailGatherTests (SphereField.SetVector + HairyBallGoal.Recount on the real field).
// No real mouse input: the pull code's public path (TailPullLayer.Begin / Drag / End) is called with screen coordinates.
// The camera is left where the scene puts it. The ball is turned (OrbitCamera.SetTurn) so the tail's spot is at the side edge of the ball on the screen.
// call: unity-test <worktree> EditMode TailPtrShots TestName
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using BeforeJam.HairyBall;
using BeforeJam.HairyBall.Comb;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class TailPtrShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "꼬리포인터3";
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
                string o = p.StandardOutput.ReadToEnd().Trim();
                p.WaitForExit(5000);
                return o;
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

    static IEnumerator Frames(int count)
    {
        for (int i = 0; i < count; i++) yield return NextFrame();
    }

    static void SetProp(object target, string name, object value)
    {
        Type type = target.GetType();
        PropertyInfo p = type.GetProperty(name, Any);
        MethodInfo set = p != null ? p.GetSetMethod(true) : null;
        if (set != null) { set.Invoke(target, new[] { value }); return; }
        FieldInfo f = type.GetField("<" + name + ">k__BackingField", Any);
        if (f != null) f.SetValue(target, value);
    }

    // the bot's clear: every hair of the real field laid toward the tail's spot, then the goal counts by itself
    static void LayTowardTail(SphereField field, HairyBallGoal goal)
    {
        Vector3 tail = goal.TailDirection;
        var vertices = field.Vertices;
        for (int i = 0; i < vertices.Count; i++)
        {
            Vector3 toward = Vector3.ProjectOnPlane(tail, vertices[i]);
            field.SetVector(i, toward.sqrMagnitude > 1e-8f ? toward.normalized : Vector3.ProjectOnPlane(Vector3.up, vertices[i]).normalized);
        }
        goal.Recount();
    }

    static string Labels()
    {
        string found = "";
        foreach (TMP_Text text in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (text.text != null && text.text.Contains("꼬리") && text.text.Length < 20) found += " [" + text.text + "]";
        return found.Length > 0 ? found : " (none)";
    }

    static Vector2 Clamp(Vector2 p)
    {
        return new Vector2(Mathf.Clamp(p.x, 50f, Screen.width - 50f), Mathf.Clamp(p.y, 50f, Screen.height - 50f));
    }

    [UnityTest]
    public IEnumerator PointerShots()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
            Append("run: commit " + Commit() + " at " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " (px from the bottom left of the screen; pointer given to TailPullLayer.Begin/Drag, no real mouse)");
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

        HairyBallGoal goal = UnityEngine.Object.FindFirstObjectByType<HairyBallGoal>();
        BallCatParts parts = UnityEngine.Object.FindFirstObjectByType<BallCatParts>();
        TailPullLayer layer = UnityEngine.Object.FindFirstObjectByType<TailPullLayer>();
        OrbitCamera orbit = UnityEngine.Object.FindFirstObjectByType<OrbitCamera>();
        CombCursor cursor = UnityEngine.Object.FindFirstObjectByType<CombCursor>();
        SphereField field = UnityEngine.Object.FindFirstObjectByType<SphereField>();
        Camera cam = layer != null ? layer.ViewCamera : null;
        Append("goal=" + (goal != null) + " parts=" + (parts != null) + " layer=" + (layer != null) + " orbit=" + (orbit != null && orbit.Target != null) + " field=" + (field != null) + " camera=" + (cam != null) + " Screen " + Screen.width + "x" + Screen.height);
        if (goal != null && parts != null && layer != null && orbit != null && orbit.Target != null && cam != null)
        {
            HairyBallSettings settings = goal.Settings;
            Transform ball = parts.transform;
            Append("settings: tailPullEnabled " + (settings != null && settings.tailPullEnabled) + " tailPullDistance " + (settings != null ? settings.tailPullDistance.ToString("0.000") : "-")
                + " (threshold px " + (settings != null ? (settings.tailPullDistance * cam.pixelHeight).ToString("0.0") : "-") + " past the tail's rest length from the root)");
            Append("before clear: camera to ball " + (cam.transform.position - ball.position).magnitude.ToString("0.000") + " ball scale " + ball.lossyScale.x.ToString("0.000") + " labels" + Labels());

            // clear by the bot: lay the real field toward the tail and let the goal count (no property is set by hand)
            bool byBot = false;
            if (field != null)
            {
                for (int i = 0; i < 30 && !goal.IsCleared; i++)
                {
                    try { LayTowardTail(field, goal); } catch (Exception e) { Append("bot: " + e.GetType().Name + " " + e.Message); break; }
                    yield return NextFrame();
                }
                byBot = goal.IsCleared;
            }
            if (!byBot)
            {
                Append("BOT CLEAR FAILED: forced by hand (Progress, IsCleared, TailShown set), the label may not say 100");
                goal.enabled = false;
                SetProp(goal, "Progress", 1f);
                SetProp(goal, "IsCleared", true);
                SetProp(goal, "TailShown", 1f);
                parts.ShowTailForCheck();
            }
            yield return Frames(60);
            Append("cleared: by bot " + byBot + " IsCleared " + goal.IsCleared + " Achievement " + goal.Achievement.ToString("0.000") + " TailScale " + parts.TailScale.ToString("0.000") + " layer.IsActive " + layer.IsActive
                + " | camera to ball " + (cam.transform.position - ball.position).magnitude.ToString("0.000") + " ball scale " + ball.lossyScale.x.ToString("0.000") + " | labels" + Labels());

            // name, side of the ball the tail's spot is turned to (+1 right, -1 left), pointer direction (zero: toward the ball's centre), length px
            string[] names = { "오른위", "안쪽", "왼" };
            float[] sides = { 1f, 1f, -1f };
            Vector2[] directions = { new Vector2(0.6f, 0.8f), Vector2.zero, new Vector2(-1f, 0.1f).normalized };
            float[] lengths = { 470f, 320f, 360f };
            float turned = 0f;
            for (int s = 0; s < names.Length; s++)
            {
                if (sides[s] != turned)
                {
                    turned = sides[s];
                    for (int k = 0; k < 2; k++)
                    {
                        Vector3 toCam = (cam.transform.position - ball.position).normalized;
                        Vector3 want = (cam.transform.right * (0.9f * turned) + toCam * 0.35f + cam.transform.up * 0.25f).normalized;
                        orbit.SetTurn(Quaternion.FromToRotation(parts.TailDirectionWorld, want) * orbit.Target.rotation);
                        yield return Frames(45);
                    }
                }
                Vector2 centre = cam.WorldToScreenPoint(ball.position);
                float radius = ((Vector2)cam.WorldToScreenPoint(ball.position + cam.transform.up * Mathf.Abs(ball.lossyScale.x)) - centre).magnitude;
                bool has = layer.TryGetTailOnScreen(out Vector2 root, out Vector2 restTip);
                Vector2 grab = Vector2.Lerp(root, restTip, 0.3f);
                bool grabbed = layer.Begin(grab);
                Vector2 direction = directions[s] == Vector2.zero ? (centre - root).normalized : directions[s];
                float thresholdPx = (settings != null ? settings.tailPullDistance : 0.25f) * cam.pixelHeight;
                // the pointer ends as far from the root as the grab was plus the whole threshold; the drag stops before, at Pulled about 0.9
                Vector2 target = Clamp(root + direction * ((grab - root).magnitude + thresholdPx));
                Vector2 pointer = grab;
                bool popped = false;
                // drag in small steps, one per frame, as a mouse would; stop just before the tail comes out
                for (int i = 1; i <= 60 && !popped && layer.Pulled < 0.88f; i++)
                {
                    pointer = Vector2.Lerp(grab, target, i / 60f);
                    popped = layer.Drag(pointer);
                    yield return NextFrame();
                }
                for (int i = 0; i < 6 && !popped; i++)
                {
                    popped = layer.Drag(pointer);
                    if (cursor != null) { try { cursor.PlaceForCheck(pointer, Vector2.zero); } catch (Exception) { } }
                    yield return NextFrame();
                }
                layer.TryGetTailOnScreen(out Vector2 rootNow, out Vector2 tipNow);
                parts.TryGetTailLine(out Vector3 rootWorld, out Vector3 _, out Vector3 tipWorld);
                float rootOff = Mathf.Abs((rootWorld - ball.position).magnitude - Mathf.Abs(ball.lossyScale.x));
                Append("shot " + names[s] + ": ball centre " + centre.ToString("0.0") + " radius px " + radius.ToString("0.0") + " | tail on screen " + has + " grabbed " + grabbed + " at " + grab.ToString("0.0")
                    + " | root " + rootNow.ToString("0.0") + " (before " + root.ToString("0.0") + ", rest tip " + restTip.ToString("0.0") + ", rest length px " + (restTip - root).magnitude.ToString("0.0") + ")"
                    + " | pointer " + pointer.ToString("0.0") + " (target " + target.ToString("0.0") + ", from ball centre px " + (pointer - centre).magnitude.ToString("0.0") + (((pointer - centre).magnitude > radius) ? " = outside the ball" : " = on the ball") + ")"
                    + " | tail tip " + tipNow.ToString("0.0") + " | pointer to tip px " + (tipNow - pointer).magnitude.ToString("0.00") + " | root to tip px " + (tipNow - rootNow).magnitude.ToString("0.0")
                    + " | root to ball surface (world) " + rootOff.ToString("0.0000") + " | Pulled " + layer.Pulled.ToString("0.000") + " IsGrabbing " + layer.IsGrabbing + " IsOut " + layer.IsOut + " popped " + popped
                    + " | labels" + Labels());

                if (File.Exists(Shot(names[s]))) File.Delete(Shot(names[s]));
                ScreenCapture.CaptureScreenshot(Shot(names[s]));
                for (int w = 0; w < 300 && !File.Exists(Shot(names[s])); w++)
                {
                    if (!popped) layer.Drag(pointer);
                    yield return null;
                }
                Append("shot " + names[s] + ": exists " + File.Exists(Shot(names[s])) + " frame " + Time.frameCount);

                // let go: the tail goes back
                layer.End();
                yield return Frames(45);
                layer.TryGetTailOnScreen(out Vector2 _, out Vector2 tipBack);
                Append("released " + names[s] + ": Pulled " + layer.Pulled.ToString("0.000") + " tail tip " + tipBack.ToString("0.0") + " rest tip before " + restTip.ToString("0.0") + " px apart " + (tipBack - restTip).magnitude.ToString("0.0"));
            }

            // the count now: Pulled = clamp01(max(|tip - root| - |grab point - root|, 0) / threshold), on the plane made at the press
            yield return Frames(30);
            if (layer.TryGetTailOnScreen(out Vector2 r2, out Vector2 t2))
            {
                float threshold2 = (settings != null ? settings.tailPullDistance : 0.25f) * cam.pixelHeight;
                // toward the root: Pulled stays 0
                Vector2 g2 = Vector2.Lerp(r2, t2, 0.6f);
                bool grabbed2 = layer.Begin(g2);
                float maxPulled = 0f;
                Vector2 near = Vector2.Lerp(r2, t2, 0.1f);
                for (int i = 1; i <= 30; i++)
                {
                    layer.Drag(Vector2.Lerp(g2, near, i / 30f));
                    maxPulled = Mathf.Max(maxPulled, layer.Pulled);
                    yield return NextFrame();
                }
                Append("toward the root: root " + r2.ToString("0.0") + " grabbed " + grabbed2 + " at " + g2.ToString("0.0") + " dragged to " + near.ToString("0.0") + " (px toward the root " + (g2 - near).magnitude.ToString("0.0") + ") | largest Pulled on the way " + maxPulled.ToString("0.000") + " IsOut " + layer.IsOut);
                layer.End();
                yield return Frames(45);

                // past the threshold: the tail comes out
                layer.TryGetTailOnScreen(out r2, out t2);
                g2 = Vector2.Lerp(r2, t2, 0.3f);
                grabbed2 = layer.Begin(g2);
                Vector2 away = new Vector2(-1f, 0.1f).normalized;
                Vector2 p2 = g2;
                bool cameOut = false;
                float pulledBefore = 0f;
                for (int i = 1; i <= 400 && !cameOut; i++)
                {
                    pulledBefore = layer.Pulled;
                    p2 = g2 + away * (i * 3f);
                    cameOut = layer.Drag(p2);
                    yield return NextFrame();
                }
                bool onScreen = p2.x >= 0f && p2.y >= 0f && p2.x <= Screen.width && p2.y <= Screen.height;
                Append("past the threshold: root " + r2.ToString("0.0") + " grabbed " + grabbed2 + " at " + g2.ToString("0.0") + " (px from the root " + (g2 - r2).magnitude.ToString("0.0") + ") | pointer when it came out " + p2.ToString("0.0") + (onScreen ? " (on the screen)" : " (OFF the screen)")
                    + " | dragged px " + (p2 - g2).magnitude.ToString("0.0") + " | farther from the root than the grab px " + ((p2 - r2).magnitude - (g2 - r2).magnitude).ToString("0.0") + " | threshold px " + threshold2.ToString("0.0")
                    + " | Pulled the step before " + pulledBefore.ToString("0.000") + " | came out " + cameOut + " IsOut " + layer.IsOut + " Pulled " + layer.Pulled.ToString("0.000"));
            }
        }
        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
    }
}
