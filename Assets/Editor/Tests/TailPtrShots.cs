// order 290 temp check, branch ttailptr only, never merged.
// The way of shooting follows origin/tspot3 Assets/Editor/Tests/MarkSpotShots.cs and the earlier CatGrowShots of this repository.
// No real mouse input: the pull code's public path (TailPullLayer.Begin / Drag / End) is called with screen coordinates.
// call: unity-test <worktree> EditMode TailPtrShots TestName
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

public class TailPtrShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "꼬리포인터";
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

    static void MakeCleared(HairyBallGoal goal)
    {
        SetProp(goal, "Progress", 1f);
        SetProp(goal, "IsCleared", true);
        SetProp(goal, "TailShown", 1f);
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
        Camera cam = layer != null ? layer.ViewCamera : null;
        Append("goal=" + (goal != null) + " parts=" + (parts != null) + " layer=" + (layer != null) + " orbit=" + (orbit != null && orbit.Target != null) + " camera=" + (cam != null) + " Screen " + Screen.width + "x" + Screen.height);
        if (goal != null && parts != null && layer != null && orbit != null && orbit.Target != null && cam != null)
        {
            HairyBallSettings settings = goal.Settings;
            Append("settings: tailPullEnabled " + (settings != null && settings.tailPullEnabled) + " tailPullDistance " + (settings != null ? settings.tailPullDistance.ToString("0.000") : "-")
                + " (threshold px " + (settings != null ? (settings.tailPullDistance * cam.pixelHeight).ToString("0.0") : "-") + ")");

            // cleared state: the goal stops counting, progress 1, cleared, tail fully shown
            goal.enabled = false;
            MakeCleared(goal);
            parts.ShowTailForCheck();
            for (int i = 0; i < 30; i++) { MakeCleared(goal); yield return NextFrame(); }

            // the tail's spot in front of the camera, tilted up a little so the tail has a line on the screen to grab
            Transform ball = parts.transform;
            Vector3 toCam = (cam.transform.position - ball.position).normalized;
            Vector3 want = (toCam + cam.transform.up * 0.45f).normalized;
            orbit.SetTurn(Quaternion.FromToRotation(parts.TailDirectionWorld, want) * orbit.Target.rotation);
            for (int i = 0; i < 90; i++) { MakeCleared(goal); yield return NextFrame(); }
            Append("cleared: IsCleared " + goal.IsCleared + " Achievement " + goal.Achievement.ToString("0.000") + " TailScale " + parts.TailScale.ToString("0.000") + " layer.IsActive " + layer.IsActive
                + " hint shown " + layer.IsHintShown + " | tail normal dot toCamera " + Vector3.Dot(parts.TailDirectionWorld, toCam).ToString("0.000"));

            string[] names = { "왼", "오른", "위" };
            Vector2[] directions = { Vector2.left, Vector2.right, Vector2.up };
            float reach = Screen.height * 0.14f;
            for (int s = 0; s < names.Length; s++)
            {
                bool has = layer.TryGetTailOnScreen(out Vector2 root, out Vector2 restTip);
                Vector2 grab = Vector2.Lerp(root, restTip, 0.3f);
                bool grabbed = layer.Begin(grab);
                // the pull is counted from the grab point on the plane, so the pointer stays under the threshold from it
                Vector2 pointer = grab + directions[s] * reach;
                bool popped = false;
                // drag in steps, one per frame, as a mouse would
                for (int i = 1; i <= 8 && !popped; i++)
                {
                    popped = layer.Drag(Vector2.Lerp(grab, pointer, i / 8f));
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
                Append("shot " + names[s] + ": tail on screen " + has + " grabbed " + grabbed + " at " + grab.ToString("0.0") + " | pointer " + pointer.ToString("0.0") + " | tail tip " + tipNow.ToString("0.0")
                    + " | pointer to tip px " + (tipNow - pointer).magnitude.ToString("0.00") + " | root " + rootNow.ToString("0.0") + " (before " + root.ToString("0.0") + ", rest tip " + restTip.ToString("0.0") + ")"
                    + " root to ball surface (world) " + rootOff.ToString("0.0000") + " | Pulled " + layer.Pulled.ToString("0.000") + " IsGrabbing " + layer.IsGrabbing + " IsOut " + layer.IsOut
                    + " | hint shown " + layer.IsHintShown + (layer.Hint != null ? " hint at screen " + ((Vector2)cam.WorldToScreenPoint(layer.Hint.transform.position)).ToString("0.0") : "")
                    + " | TailFur " + (parts.TailFur != null && parts.TailFur.activeInHierarchy));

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
                yield return Frames(90);
                layer.TryGetTailOnScreen(out Vector2 _, out Vector2 tipBack);
                Append("released " + names[s] + ": Pulled " + layer.Pulled.ToString("0.000") + " tail tip " + tipBack.ToString("0.0") + " rest tip before " + restTip.ToString("0.0") + " px apart " + (tipBack - restTip).magnitude.ToString("0.0"));
            }
        }
        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
    }
}
