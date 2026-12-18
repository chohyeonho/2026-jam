// order 278 temp check, branch tcat-lav only, never merged.
// The way of shooting follows origin/tbg-d BgDBackdropShots.cs and origin/tspark3 CombSparkShots.cs of this repository.
// call: unity-test <worktree> EditMode CatLavShots TestName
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

public class CatLavShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "고양이보라3_세기낮춤";
    const string CatScenePath = "Assets/Scenes/BallCatSandbox.unity";
    const string BallScenePath = "Assets/Scenes/HairyBallSandbox.unity";
    const int DragCap = 600;
    const float DragHalfDegrees = 15f;
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    static string Report => Folder + Tag + "_look.txt";
    static string Shot(string name) => Folder + Tag + "_" + name + ".png";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static void Call(object target, string method, params object[] args)
    {
        if (target == null) return;
        try
        {
            foreach (MethodInfo m in target.GetType().GetMethods(Any))
            {
                if (m.Name != method || m.GetParameters().Length != args.Length) continue;
                m.Invoke(target, args);
                return;
            }
            Append("no method " + method + " with " + args.Length + " args on " + target.GetType().Name);
        }
        catch (Exception ex) { Append("call " + method + " exception: " + ex.Message + (ex.InnerException != null ? " / " + ex.InnerException.Message : "")); }
    }

    static MonoBehaviour Orbit()
    {
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (m != null && m.GetType().Name == "OrbitCamera") return m;
        return null;
    }

    static IEnumerator Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            int frame = Time.frameCount;
            double from = EditorApplication.timeSinceStartup;
            do { yield return null; } while (Time.frameCount == frame && EditorApplication.timeSinceStartup - from < 2);
        }
    }

    static IEnumerator Seconds(double seconds)
    {
        double from = EditorApplication.timeSinceStartup;
        while (EditorApplication.timeSinceStartup - from < seconds) yield return null;
    }

    static IEnumerator Capture(string name)
    {
        try { if (File.Exists(Shot(name))) File.Delete(Shot(name)); } catch (Exception) { }
        int super = Mathf.Max(1, Mathf.RoundToInt(1920f / Mathf.Max(1, Screen.width)));
        ScreenCapture.CaptureScreenshot(Shot(name), super);
        for (int i = 0; i < 300 && !File.Exists(Shot(name)); i++) yield return null;
        HairyBallGoal goal = UnityEngine.Object.FindFirstObjectByType<HairyBallGoal>();
        Append("shot " + name + ": exists " + File.Exists(Shot(name)) + " Screen " + Screen.width + "x" + Screen.height + " super " + super
            + " Achievement " + (goal != null ? goal.Achievement.ToString("0.000") + " IsCleared " + goal.IsCleared : "-"));
        for (int i = 0; i < 4; i++) yield return null;
    }

    static Vector3 OnBall(Vector3 tail, float theta, float phi)
    {
        Vector3 side = Vector3.Cross(tail, Vector3.up).normalized;
        Vector3 other = Vector3.Cross(tail, side).normalized;
        float t = theta * Mathf.Deg2Rad, p = phi * Mathf.Deg2Rad;
        return (tail * Mathf.Cos(t) + (side * Mathf.Cos(p) + other * Mathf.Sin(p)) * Mathf.Sin(t)).normalized;
    }

    static void Drag(HairyBallBrush brush, HairyBallGoal goal, float radius, float thetaFrom, float thetaTo, float phi)
    {
        Vector3 tail = goal.TailDirection;
        Vector3 a = OnBall(tail, Mathf.Clamp(thetaFrom, 2f, 178f), phi);
        Vector3 b = OnBall(tail, Mathf.Clamp(thetaTo, 2f, 178f), phi);
        float angle = Vector3.Angle(a, b) * Mathf.Deg2Rad;
        int steps = Mathf.Max(1, Mathf.CeilToInt(angle / Mathf.Max(radius * 0.5f, 1e-3f)));
        Vector3 previous = a;
        for (int i = 1; i <= steps; i++)
        {
            Vector3 current = Vector3.Slerp(a, b, i / (float)steps).normalized;
            brush.Stroke(previous, current);
            previous = current;
        }
        Call(goal, "Recount");
    }

    static IEnumerator BrushTo(HairyBallBrush brush, HairyBallGoal goal, float target)
    {
        if (brush == null || goal == null) yield break;
        float radius = 0.3f;
        object s = goal.Settings;
        try
        {
            FieldInfo f = s != null ? s.GetType().GetField("brushRadius", Any) : null;
            if (f != null) radius = (float)f.GetValue(s);
        }
        catch (Exception) { }
        Vector3 tail = goal.TailDirection;
        brush.enabled = false;
        int drags = 0, lastRegion = -1, repeats = 0;
        FieldInfo spillField = s != null ? s.GetType().GetField("combSpill", Any) : null;
        bool spillWas = spillField != null && (bool)spillField.GetValue(s);
        for (int round = 0; round < 2; round++)
        {
            if (round == 1)
            {
                if (target <= 1f || goal.IsCleared || spillField == null) break;
                Append("spill on: not cleared after " + drags + " drags; combSpill = false in the test only");
                spillField.SetValue(s, false);
                drags = 0;
            }
            while (goal.Achievement < target && !goal.IsCleared && drags < DragCap && goal.TryGetNextRegion(out Vector3 center))
            {
                repeats = goal.NextRegion == lastRegion ? repeats + 1 : 0;
                lastRegion = goal.NextRegion;
                float theta = Vector3.Angle(center, tail);
                Vector3 side = Vector3.Cross(tail, Vector3.up).normalized;
                Vector3 other = Vector3.Cross(tail, side).normalized;
                float phi = Mathf.Atan2(Vector3.Dot(center, other), Vector3.Dot(center, side)) * Mathf.Rad2Deg;
                float shift = repeats % 3 == 1 ? 10f : repeats % 3 == 2 ? -10f : 0f;
                phi += shift / Mathf.Max(Mathf.Sin(theta * Mathf.Deg2Rad), 0.2f);
                Drag(brush, goal, radius, theta + DragHalfDegrees, theta - DragHalfDegrees, phi);
                drags++;
                if (drags % 4 == 0) yield return null;
            }
        }
        if (spillField != null) spillField.SetValue(s, spillWas);
        brush.enabled = true;
        Append("brushed to " + target.ToString("0.00") + ": drags " + drags + " Achievement " + goal.Achievement.ToString("0.000") + " IsCleared " + goal.IsCleared);
        WarpLevel level = UnityEngine.Object.FindFirstObjectByType<WarpLevel>();
        BallBackdropWarp warp = UnityEngine.Object.FindFirstObjectByType<BallBackdropWarp>();
        if (level != null)
        {
            Call(level, "MarkTouched");
            for (int i = 0; i < 30; i++) Call(level, "Step", 1f / 30f, goal.Achievement, goal.IsCleared);
        }
        Call(warp, "Push", 1f);
        for (int i = 0; i < 6; i++) yield return null;
        Call(warp, "Push", 1f);
        yield return null;
    }

    // Drags the comb along a screen line and shoots once sparks came, as CombSparkShots does; shoots at the middle of the drag when none came.
    static IEnumerator DragAndShoot(string name, HairyBallBrush brush, CombCursor cursor, Camera cam)
    {
        CombSpark spark = UnityEngine.Object.FindFirstObjectByType<CombSpark>();
        FieldInfo draggingField = typeof(HairyBallBrush).GetField("dragging", Any);
        FieldInfo lastLocalField = typeof(HairyBallBrush).GetField("lastLocal", Any);
        FieldInfo f = typeof(HairyBallBrush).GetField("field", Any);
        var sphere = f != null ? f.GetValue(brush) as Component : null;
        Transform fieldTransform = sphere != null ? sphere.transform : brush.transform;
        Vector3 c = cam.WorldToScreenPoint(CombCursor.BallCenter(brush));
        Vector2 center = new Vector2(c.x, c.y);
        float d = CombCursor.BallScreenDiameter(brush);
        Vector2 from = center + new Vector2(0.36f * d, 0.3f * d), to = center + new Vector2(0.2f * d, -0.3f * d);
        float cell = cam.pixelWidth / 240f;
        int frames = Mathf.Max(2, Mathf.CeilToInt((to - from).magnitude / (cell * 2f)));
        int start = spark != null ? spark.Emitted : 0;
        bool shot = false, hasPrevious = false;
        Vector3 previous = Vector3.zero;
        brush.enabled = false;
        cursor.PlaceForCheck(from, to - from);
        for (int i = 0; i <= frames; i++)
        {
            Vector2 at = Vector2.Lerp(from, to, i / (float)frames);
            cursor.PinnedScreenPosition = at;
            Ray ray = cam.ScreenPointToRay(new Vector3(at.x, at.y, 0f));
            if (Physics.Raycast(ray, out RaycastHit hit, 100f) && fieldTransform.InverseTransformPoint(hit.point).sqrMagnitude >= 1e-12f)
            {
                Vector3 local = fieldTransform.InverseTransformPoint(hit.point).normalized;
                if (hasPrevious) brush.Stroke(previous, local);
                previous = local;
                hasPrevious = true;
                if (lastLocalField != null) lastLocalField.SetValue(brush, local);
                if (draggingField != null) draggingField.SetValue(brush, true);
            }
            IEnumerator w = Frames(1);
            while (w.MoveNext()) yield return w.Current;
            bool sparks = spark != null && spark.Emitted - start >= 3;
            if (!shot && (sparks || i >= frames * 2 / 3))
            {
                shot = true;
                Append(name + " at move " + i + " of " + frames + " comb " + at.ToString("0") + " sparks emitted " + (spark != null ? spark.Emitted - start : -1) + " active " + (spark != null ? spark.Active : -1));
                IEnumerator e = Capture(name);
                while (e.MoveNext()) yield return e.Current;
            }
        }
        if (draggingField != null) draggingField.SetValue(brush, false);
        brush.enabled = true;
    }

    [UnityTest]
    public IEnumerator Shots()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Append("begin " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            EditorSceneManager.OpenScene(CatScenePath, OpenSceneMode.Single);
        }
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Append("in play: " + EditorApplication.isPlaying + " scene " + SceneManager.GetActiveScene().name);
        double t0 = EditorApplication.timeSinceStartup;
        int f0 = Time.frameCount;
        while (EditorApplication.timeSinceStartup - t0 < 1 || Time.frameCount - f0 < 15)
        {
            if (EditorApplication.timeSinceStartup - t0 > 60) { Append("frames do not advance"); break; }
            yield return null;
        }
        IEnumerator e;
        CombCursor cursor = UnityEngine.Object.FindFirstObjectByType<CombCursor>();
        HairyBallBrush brush = cursor != null ? cursor.Brush : UnityEngine.Object.FindFirstObjectByType<HairyBallBrush>();
        HairyBallGoal goal = UnityEngine.Object.FindFirstObjectByType<HairyBallGoal>();
        Camera cam = brush != null ? CombCursor.ViewCamera(brush) : Camera.main;
        MonoBehaviour orbit = Orbit();
        HairyBallSettings settings = goal != null ? goal.Settings : null;
        Append("cursor=" + (cursor != null) + " brush=" + (brush != null) + " goal=" + (goal != null) + " orbit=" + (orbit != null) + " settings " + (settings != null ? settings.name + " catFace " + settings.catFace + " ribbon " + settings.ribbon + " ramp " + (settings.furRamp != null ? settings.furRamp.Length : 0) : "none"));
        if (cursor != null) cursor.PlaceForCheck(new Vector2(Screen.width * 0.88f, Screen.height * 0.82f), Vector2.zero);
        e = Frames(6); while (e.MoveNext()) yield return e.Current;
        e = Capture("0"); while (e.MoveNext()) yield return e.Current;

        Call(orbit, "SetTurn", 90f, 0f);
        e = Frames(8); while (e.MoveNext()) yield return e.Current;
        e = Capture("옆"); while (e.MoveNext()) yield return e.Current;
        Call(orbit, "SetTurn", 0f, 0f);
        e = Frames(4); while (e.MoveNext()) yield return e.Current;

        e = BrushTo(brush, goal, 0.5f); while (e.MoveNext()) yield return e.Current;
        if (brush != null && cursor != null && cam != null)
        {
            e = DragAndShoot("빗는중50", brush, cursor, cam); while (e.MoveNext()) yield return e.Current;
        }
        if (!File.Exists(Shot("빗는중50"))) { e = Capture("빗는중50"); while (e.MoveNext()) yield return e.Current; }

        if (cursor != null) cursor.PlaceForCheck(new Vector2(Screen.width * 0.88f, Screen.height * 0.82f), Vector2.zero);
        e = BrushTo(brush, goal, 2f); while (e.MoveNext()) yield return e.Current;
        Call(orbit, "SetTurn", 120f, 0f);
        e = Seconds(1.5); while (e.MoveNext()) yield return e.Current;
        e = Capture("100꼬리"); while (e.MoveNext()) yield return e.Current;

        try { EditorSceneManager.LoadSceneInPlayMode(BallScenePath, new LoadSceneParameters(LoadSceneMode.Single)); }
        catch (Exception ex) { Append("load 2F exception: " + ex.Message); }
        e = Seconds(1.5); while (e.MoveNext()) yield return e.Current;
        e = Frames(10); while (e.MoveNext()) yield return e.Current;
        Append("2F scene " + SceneManager.GetActiveScene().name);
        CombCursor cursor2 = UnityEngine.Object.FindFirstObjectByType<CombCursor>();
        if (cursor2 != null) cursor2.PlaceForCheck(new Vector2(Screen.width * 0.88f, Screen.height * 0.82f), Vector2.zero);
        e = Frames(6); while (e.MoveNext()) yield return e.Current;
        e = Capture("2층그대로"); while (e.MoveNext()) yield return e.Current;

        yield return new ExitPlayMode();
        Append("back in edit mode");
        if (!File.Exists(Shot("0"))) Assert.Fail("no picture (log " + Report + ")");
    }
}
