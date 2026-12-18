// order 290 temp check, branch ttailedge only, never merged.
// Written after the earlier shooting test of this repository (TailPtrShots, branch ttailptr3): same way of clearing (SphereField.SetVector + HairyBallGoal.Recount on the real field) and of shooting.
// No real mouse input: the pull code's public path (TailPullLayer.Begin / Drag / End) is called with screen coordinates.
// The ball is turned (OrbitCamera.SetTurn) so the tail's spot is at the right side of the ball on the screen.
// call: unity-test <worktree> EditMode TailEdgeShots TestName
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

public class TailEdgeShots
{
    const string Folder = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/";
    const string Tag = "꼬리가장자리";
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

    // the grab point: on the tail's line at 0.8 from the root, or the farthest point nearer the root that is still on the screen (5 px in)
    static Vector2 GrabPoint(Vector2 root, Vector2 tip, Vector2 size, out float at)
    {
        at = 0.8f;
        Vector2 p = Vector2.Lerp(root, tip, at);
        while (at > 0.1f && (p.x < 5f || p.y < 5f || p.x > size.x - 5f || p.y > size.y - 5f))
        {
            at -= 0.05f;
            p = Vector2.Lerp(root, tip, at);
        }
        return p;
    }

    [UnityTest]
    public IEnumerator EdgeShots()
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
            var size = new Vector2(cam.pixelWidth, cam.pixelHeight);
            float share = settings != null ? settings.tailPullEdgeShare : 0.03f;
            float band = Mathf.Min(size.x, size.y) * share;
            float thresholdPx = (settings != null ? settings.tailPullDistance : 0.25f) * cam.pixelHeight;
            Append("settings: tailPullEnabled " + (settings != null && settings.tailPullEnabled) + " tailPullDistance " + (settings != null ? settings.tailPullDistance.ToString("0.000") : "-") + " (threshold px " + thresholdPx.ToString("0.0") + ")"
                + " tailPullEdgeShare " + share.ToString("0.000") + " (edge band px " + band.ToString("0.0") + " of the camera's " + size.x.ToString("0") + "x" + size.y.ToString("0") + ")");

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
                Append("BOT CLEAR FAILED: forced by hand (Progress, IsCleared, TailShown set)");
                goal.enabled = false;
                SetProp(goal, "Progress", 1f);
                SetProp(goal, "IsCleared", true);
                SetProp(goal, "TailShown", 1f);
                parts.ShowTailForCheck();
            }
            yield return Frames(60);
            Append("cleared: by bot " + byBot + " IsCleared " + goal.IsCleared + " Achievement " + goal.Achievement.ToString("0.000") + " TailScale " + parts.TailScale.ToString("0.000") + " layer.IsActive " + layer.IsActive);

            // turn the ball so the tail's spot is at the right side
            for (int k = 0; k < 2; k++)
            {
                Vector3 toCam = (cam.transform.position - ball.position).normalized;
                Vector3 want = (cam.transform.right * 0.9f + toCam * 0.35f + cam.transform.up * 0.25f).normalized;
                orbit.SetTurn(Quaternion.FromToRotation(parts.TailDirectionWorld, want) * orbit.Target.rotation);
                yield return Frames(45);
            }

            // 1) grabbed near the edge, dragged toward the root, let go: the tail must not come out
            bool has = layer.TryGetTailOnScreen(out Vector2 root, out Vector2 restTip);
            bool tipOn = restTip.x >= 0f && restTip.y >= 0f && restTip.x <= size.x && restTip.y <= size.y;
            Append("tail at rest: on screen " + has + " root " + root.ToString("0.0") + " tip " + restTip.ToString("0.0") + (tipOn ? " (tip on the screen)" : " (tip OFF the screen)") + " length px " + (restTip - root).magnitude.ToString("0.0")
                + " | room from the tip to the screen's right edge px " + (size.x - restTip.x).ToString("0.0"));
            Vector2 grab = GrabPoint(root, restTip, size, out float at);
            bool grabInBand = TailPullLogic.InEdgeBand(grab, size, share);
            bool grabbed = layer.Begin(grab);
            Vector2 near = Vector2.Lerp(root, restTip, 0.1f);
            float maxPulled = 0f;
            int stepsInBand = 0;
            bool outOnTheWay = false;
            for (int i = 1; i <= 40; i++)
            {
                Vector2 p = Vector2.Lerp(grab, near, i / 40f);
                if (TailPullLogic.InEdgeBand(p, size, share)) stepsInBand++;
                outOnTheWay |= layer.Drag(p);
                maxPulled = Mathf.Max(maxPulled, layer.Pulled);
                yield return NextFrame();
            }
            layer.End();
            yield return Frames(45);
            Append("toward the root: grabbed " + grabbed + " at " + grab.ToString("0.0") + " (" + at.ToString("0.00") + " of the tail from the root, " + (grabInBand ? "in the edge band" : "not in the edge band") + ", px from the root " + (grab - root).magnitude.ToString("0.0") + ")"
                + " dragged to " + near.ToString("0.0") + " (px toward the root " + (grab - near).magnitude.ToString("0.0") + ", steps in the edge band " + stepsInBand + " of 40)"
                + " | largest Pulled on the way " + maxPulled.ToString("0.000") + " came out on the way " + outOnTheWay + " | after letting go: Pulled " + layer.Pulled.ToString("0.000") + " IsOut " + layer.IsOut);

            // 2) grabbed at the tail's end side, dragged outward (away from the root) to the screen's edge: the tail comes out at the edge band
            has = layer.TryGetTailOnScreen(out root, out restTip);
            grab = GrabPoint(root, restTip, size, out at);
            grabInBand = TailPullLogic.InEdgeBand(grab, size, share);
            grabbed = layer.Begin(grab);
            Vector2 outward = (grab - root).normalized;
            Vector2 pointer = grab;
            bool popped = false;
            bool shot = false;
            float pulledAtShot = -1f, pulledBeforeBand = -1f, pulledInBand = -1f;
            Vector2 pointerBeforeBand = grab, pointerInBand = grab;
            for (int i = 1; i <= 800 && !popped && grabbed; i++)
            {
                Vector2 next = grab + outward * (i * 3f);
                bool nextIn = TailPullLogic.InEdgeBand(next, size, share);
                if (!shot && (nextIn || layer.Pulled >= 0.9f))
                {
                    // the step just before the tail comes out: shoot here
                    shot = true;
                    pulledAtShot = layer.Pulled;
                    if (cursor != null) { try { cursor.PlaceForCheck(pointer, Vector2.zero); } catch (Exception) { } }
                    yield return NextFrame();
                    try { if (File.Exists(Shot("앞"))) File.Delete(Shot("앞")); } catch (Exception) { }
                    ScreenCapture.CaptureScreenshot(Shot("앞"));
                    for (int w = 0; w < 300 && !File.Exists(Shot("앞")); w++)
                    {
                        layer.Drag(pointer);
                        yield return null;
                    }
                    Append("shot 앞: exists " + File.Exists(Shot("앞")) + " pointer " + pointer.ToString("0.0") + " Pulled " + pulledAtShot.ToString("0.000") + " IsOut " + layer.IsOut + " frame " + Time.frameCount);
                }
                float before = layer.Pulled;
                Vector2 beforePointer = pointer;
                pointer = next;
                popped = layer.Drag(pointer);
                if (nextIn && pulledInBand < 0f)
                {
                    pulledBeforeBand = before;
                    pointerBeforeBand = beforePointer;
                    pulledInBand = layer.Pulled;
                    pointerInBand = pointer;
                }
                yield return NextFrame();
            }
            bool onScreen = pointer.x >= 0f && pointer.y >= 0f && pointer.x <= size.x && pointer.y <= size.y;
            Append("outward to the edge: root " + root.ToString("0.0") + " grabbed " + grabbed + " at " + grab.ToString("0.0") + " (" + at.ToString("0.00") + " of the tail from the root, " + (grabInBand ? "in the edge band" : "not in the edge band") + ", px from the root " + (grab - root).magnitude.ToString("0.0") + ")"
                + " direction " + outward.ToString("0.00"));
            Append("outward to the edge: the step before the edge band: pointer " + pointerBeforeBand.ToString("0.0") + " Pulled " + pulledBeforeBand.ToString("0.000")
                + " | the step in the edge band: pointer " + pointerInBand.ToString("0.0") + " Pulled " + pulledInBand.ToString("0.000")
                + (pulledInBand < 0f ? " (the pointer never came into the edge band)" : ""));
            Append("outward to the edge: came out " + popped + " IsOut " + layer.IsOut + " Pulled " + layer.Pulled.ToString("0.000") + " | pointer when it ended " + pointer.ToString("0.0") + (onScreen ? " (on the screen)" : " (OFF the screen)")
                + " | dragged px " + (pointer - grab).magnitude.ToString("0.0") + " | threshold px " + thresholdPx.ToString("0.0") + " (the edge made it come out " + (popped && (pointer - grab).magnitude < thresholdPx) + ")");
        }
        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
    }
}
