// order 290 temp check, branch ttailsnap only, never merged.
// The way of shooting follows origin/tmeteor7 Assets/Editor/Tests/MeteorFinalShots.cs and the earlier TailPtrShots (branch ttailptr3) of this repository.
// No real mouse input: the pull code's public path (TailPullLayer.Begin / Drag) is called with screen coordinates, one step a frame.
// The clear is the bot's: every hair of the real field laid toward the tail's spot, then HairyBallGoal.Recount.
// call: unity-test <worktree> EditMode TailSnapShots TestName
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

public class TailSnapShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "꼬리퉁";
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

    static string State(HairyBallGoal goal, BallCatParts parts, TailPullLayer layer, Vector2 restTip, Vector2 pulledTip)
    {
        layer.TryGetTailOnScreen(out Vector2 root, out Vector2 tip);
        parts.TryGetTailLine(out Vector3 rootWorld, out Vector3 _, out Vector3 _);
        Transform ball = parts.transform;
        float rootOff = Mathf.Abs((rootWorld - ball.position).magnitude - Mathf.Abs(ball.lossyScale.x));
        Vector2 pullDir = pulledTip - restTip;
        float along = pullDir.sqrMagnitude > 1e-6f ? Vector2.Dot(tip - restTip, pullDir.normalized) : 0f;
        return "tail tip " + tip.ToString("0.0") + " | root " + root.ToString("0.0") + " | root to tip px " + (tip - root).magnitude.ToString("0.0")
            + " | rest tip " + restTip.ToString("0.0") + " | tip from rest px " + (tip - restTip).magnitude.ToString("0.0") + " (along the pull " + along.ToString("0.0") + ", below 0 = past the rest place)"
            + " | root to ball surface (world) " + rootOff.ToString("0.0000")
            + " | IsCleared " + goal.IsCleared + " Pulled " + layer.Pulled.ToString("0.000") + " IsGrabbing " + layer.IsGrabbing + " IsOut " + layer.IsOut
            + " burst " + (layer.Burst != null ? (layer.Burst.gameObject.activeInHierarchy ? "shown" : "hidden") : "none")
            + " | goal enabled " + goal.enabled + " | errors " + errors;
    }

    static IEnumerator Take(string name, string what, TailPullLayer layer, bool hold, Vector2 pointer)
    {
        if (File.Exists(Shot(name))) File.Delete(Shot(name));
        ScreenCapture.CaptureScreenshot(Shot(name));
        Append("shot " + name + " asked at frame " + Time.frameCount + " unscaled " + Time.unscaledTime.ToString("0.000") + " | " + what);
        for (int w = 0; w < 300 && !File.Exists(Shot(name)); w++)
        {
            if (hold) layer.Drag(pointer);
            yield return null;
        }
        Append("shot " + name + ": exists " + File.Exists(Shot(name)) + " frame " + Time.frameCount + " unscaled " + Time.unscaledTime.ToString("0.000") + " Screen " + Screen.width + "x" + Screen.height);
    }

    [UnityTest]
    public IEnumerator Shots()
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
        errors = 0;
        Application.logMessageReceived += OnLog;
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
        SphereField field = UnityEngine.Object.FindFirstObjectByType<SphereField>();
        Camera cam = layer != null ? layer.ViewCamera : null;
        Append("goal=" + (goal != null) + " parts=" + (parts != null) + " layer=" + (layer != null) + " orbit=" + (orbit != null && orbit.Target != null) + " field=" + (field != null) + " camera=" + (cam != null) + " Screen " + Screen.width + "x" + Screen.height);
        if (goal != null && parts != null && layer != null && orbit != null && orbit.Target != null && cam != null)
        {
            HairyBallSettings settings = goal.Settings;
            Transform ball = parts.transform;
            float thresholdPx = (settings != null ? settings.tailPullDistance : 0.45f) * cam.pixelHeight;
            Append("settings: tailPullEnabled " + (settings != null && settings.tailPullEnabled) + " tailPullDistance " + (settings != null ? settings.tailPullDistance.ToString("0.000") : "-") + " (threshold px " + thresholdPx.ToString("0.0") + ")");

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
                Append("BOT CLEAR FAILED: forced by hand (Progress, IsCleared, TailShown set by reflection)");
                SetProp(goal, "Progress", 1f);
                SetProp(goal, "IsCleared", true);
                SetProp(goal, "TailShown", 1f);
            }
            yield return Frames(60);
            Append("cleared: by bot " + byBot + " IsCleared " + goal.IsCleared + " progress " + (goal.Progress * 100f).ToString("0.0") + "% layer.IsActive " + layer.IsActive);

            // turn the ball so the tail's spot is at the right edge of the ball on the screen, a little toward the camera
            for (int k = 0; k < 2; k++)
            {
                Vector3 toCam = (cam.transform.position - ball.position).normalized;
                Vector3 want = (cam.transform.right * 0.9f + toCam * 0.35f + cam.transform.up * 0.25f).normalized;
                orbit.SetTurn(Quaternion.FromToRotation(parts.TailDirectionWorld, want) * orbit.Target.rotation);
                yield return Frames(45);
            }

            bool has = layer.TryGetTailOnScreen(out Vector2 root, out Vector2 restTip);
            Vector2 centre = cam.WorldToScreenPoint(ball.position);
            Vector2 grab = Vector2.Lerp(root, restTip, 0.3f);
            Append("rest: tail on screen " + has + " ball centre " + centre.ToString("0.0") + " | " + State(goal, parts, layer, restTip, restTip));
            bool grabbed = layer.Begin(grab);
            // pull away from the ball's centre, to the right and a little up; if the room to the right edge is short, pull up and right
            Vector2 direction = new Vector2(1f, 0.15f).normalized;
            float band = Mathf.Min(Screen.width, Screen.height) * (settings != null ? settings.tailPullEdgeShare : 0.03f);
            float room = Screen.width - band - 10f - grab.x;
            if (room < thresholdPx * 1.1f) direction = new Vector2(0.45f, 0.9f).normalized;
            Append("grab: grabbed " + grabbed + " at " + grab.ToString("0.0") + " direction " + direction.ToString("0.00") + " room to the right edge band px " + room.ToString("0.0") + " edge band px " + band.ToString("0.0"));

            Vector2 pointer = grab;
            bool popped = false;
            int step = 0;
            // 6 px a frame, as a mouse would, until Pulled is about 0.9
            for (; step < 400 && !popped && layer.Pulled < 0.9f; step++)
            {
                pointer = grab + direction * ((step + 1) * 6f);
                popped = layer.Drag(pointer);
                yield return NextFrame();
            }
            for (int i = 0; i < 6 && !popped; i++)
            {
                popped = layer.Drag(pointer);
                yield return NextFrame();
            }
            layer.TryGetTailOnScreen(out Vector2 _, out Vector2 pulledTip);
            yield return Take("당김", "pointer " + pointer.ToString("0.0") + " popped " + popped + " | " + State(goal, parts, layer, restTip, pulledTip), layer, !popped, pointer);

            // go on until the pull is enough: that moment is the clear
            for (; step < 800 && !popped; step++)
            {
                pointer = grab + direction * ((step + 1) * 6f);
                layer.TryGetTailOnScreen(out Vector2 _, out pulledTip);
                popped = layer.Drag(pointer);
                if (!popped) yield return NextFrame();
            }
            float at = Time.unscaledTime;
            int atFrame = Time.frameCount;
            Append("enough: popped " + popped + " pointer " + pointer.ToString("0.0") + " (from the grab px " + (pointer - grab).magnitude.ToString("0.0") + ") tip just before " + pulledTip.ToString("0.0") + " | " + State(goal, parts, layer, restTip, pulledTip));

            // every frame of the way back, so a jump shows in the numbers
            bool tookPast = false, tookStill = false;
            for (int i = 0; i < 2000 && Time.unscaledTime - at < 1.6f; i++)
            {
                yield return NextFrame();
                float since = Time.unscaledTime - at;
                Append("  +" + since.ToString("0.000") + "s frame " + (Time.frameCount - atFrame) + " | " + State(goal, parts, layer, restTip, pulledTip));
                if (!tookPast && since >= 0.12f)
                {
                    tookPast = true;
                    yield return Take("지나침", "since enough " + since.ToString("0.000") + "s | " + State(goal, parts, layer, restTip, pulledTip), layer, false, pointer);
                }
                else if (!tookStill && since >= 0.7f)
                {
                    tookStill = true;
                    yield return Take("멎음", "since enough " + since.ToString("0.000") + "s | " + State(goal, parts, layer, restTip, pulledTip), layer, false, pointer);
                }
            }
            layer.End();
            yield return Frames(10);
            Append("end: " + State(goal, parts, layer, restTip, pulledTip));
        }
        Application.logMessageReceived -= OnLog;
        Append("errors logged in play: " + errors);
        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
    }
}
