// 주문 289의 temp 확인. 임시 가지(tbg-a, tbg-b)에만 둔다. develop에 합치지 않는다.
// 찍는 방식은 origin/tshot3 의 Assets/Editor/Tests/OrderShotTests.cs (f83576c, 그 앞은 origin/tshot2 의 e27bd03)를 따랐다.
// EditMode [UnityTest] 안에서 BallCatSandbox 를 열어 Play 에 들어가, 달성도 0 한 장과 0.5쯤 한 장을 화면 최종 그림으로 찍는다.
// 부르는 줄: unity-test <worktree> EditMode BackdropShotTests TestName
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

public class BgEBackdropShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "배경E";
    const string CatScenePath = "Assets/Scenes/BallCatSandbox.unity";
    const int DragCap = 600;
    const float DragHalfDegrees = 15f;
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    static string Report => Folder + Tag + "_look.txt";
    static string Shot(string name) => Folder + Tag + "_" + name + ".png";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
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
        goal.Recount();
    }

    static IEnumerator Capture(string name)
    {
        if (File.Exists(Shot(name))) File.Delete(Shot(name));
        ScreenCapture.CaptureScreenshot(Shot(name));
        for (int i = 0; i < 300 && !File.Exists(Shot(name)); i++) yield return null;
        Append("shot " + name + ": exists " + File.Exists(Shot(name)) + " frame " + Time.frameCount + " Screen " + Screen.width + "x" + Screen.height);
        for (int i = 0; i < 4; i++) yield return null;
    }

    static void Look(string when, HairyBallGoal goal, WarpLevel level, BallBackdropWarp warp)
    {
        Append(when + ": Achievement " + (goal != null ? goal.Achievement.ToString("0.000") : "-") + " IsCleared " + (goal != null && goal.IsCleared)
            + " WarpLevel " + (level != null ? level.Level.ToString("0.000") + " raw " + level.Raw.ToString("0.000") + " touched " + level.Touched : "none")
            + " BackdropWarp.Level " + (warp != null ? warp.Level.ToString("0.000") : "none"));
        foreach (BallBackdrop b in UnityEngine.Object.FindObjectsByType<BallBackdrop>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var r = b.GetComponent<MeshRenderer>();
            Material m = r != null ? r.sharedMaterial : null;
            Texture tex = m != null && m.HasProperty(BallBackdrop.TextureProperty) ? m.GetTexture(BallBackdrop.TextureProperty) : null;
            Append(when + " backdrop: active " + b.gameObject.activeInHierarchy + " shader " + (m != null && m.shader != null ? m.shader.name : "none")
                + " texture " + (tex != null ? tex.name + " " + tex.width + "x" + tex.height : "none") + " position " + b.transform.position + " scale " + b.transform.lossyScale);
            if (m != null)
            {
                Vector4[] shapes = m.GetVectorArray("_WarpPinchShape");
                Append(when + " warp: _WarpBall " + m.GetVector("_WarpBall").ToString("0.00") + " _WarpParams " + m.GetVector("_WarpParams").ToString("0.00")
                    + " _WarpExtra " + m.GetVector("_WarpExtra").ToString("0.00") + " _WarpShift " + m.GetVector("_WarpShift").ToString("0.00")
                    + " _WarpPinchShape " + (shapes != null && shapes.Length > 1 ? shapes[0].ToString("0.00") + " " + shapes[1].ToString("0.00") : "none"));
            }
        }
    }

    [UnityTest]
    public IEnumerator BackdropShots()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Append("begin " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            EditorSceneManager.OpenScene(CatScenePath, OpenSceneMode.Single);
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
        HairyBallBrush brush = cursor != null ? cursor.Brush : UnityEngine.Object.FindFirstObjectByType<HairyBallBrush>();
        HairyBallGoal goal = UnityEngine.Object.FindFirstObjectByType<HairyBallGoal>();
        WarpLevel level = UnityEngine.Object.FindFirstObjectByType<WarpLevel>();
        BallBackdropWarp warp = UnityEngine.Object.FindFirstObjectByType<BallBackdropWarp>();
        Append("cursor=" + (cursor != null) + " brush=" + (brush != null) + " goal=" + (goal != null) + " warpLevel=" + (level != null) + " backdropWarp=" + (warp != null));
        // 빗은 공 밖 오른쪽 위에 세워 둔다.
        if (cursor != null) cursor.PlaceForCheck(new Vector2(Screen.width * 0.88f, Screen.height * 0.82f), Vector2.zero);
        for (int i = 0; i < 4; i++) yield return null;

        Look("0", goal, level, warp);
        IEnumerator e = Capture("0");
        while (e.MoveNext()) yield return e.Current;

        // 털 색 견줌: 배경 색 지키기를 끄면(HDR이 켜진다) 털 색이 달라지는지 한 장 찍고 되돌린다.
        if (goal != null)
        {
            object s0 = goal.Settings;
            FieldInfo keep = s0 != null ? s0.GetType().GetField("backdropKeepsColor", Any) : null;
            if (keep != null && false)
            {
                Camera cam0 = Camera.main;
                Append("keep on: allowHDR " + (cam0 != null && cam0.allowHDR));
                keep.SetValue(s0, false);
                for (int i = 0; i < 6; i++) yield return null;
                Append("keep off: allowHDR " + (cam0 != null && cam0.allowHDR));
                e = Capture("0_hdr");
                while (e.MoveNext()) yield return e.Current;
                keep.SetValue(s0, true);
                for (int i = 0; i < 6; i++) yield return null;
            }
        }

        float[] targets = { 0.22f, 0.5f, 2f };
        string[] names = { "23", "50", "100" };
        for (int stage = 0; stage < targets.Length; stage++)
        {
            e = BrushTo(brush, goal, level, warp, targets[stage]);
            while (e.MoveNext()) yield return e.Current;
            Look(names[stage], goal, level, warp);
            e = Capture(names[stage]);
            while (e.MoveNext()) yield return e.Current;
        }

        for (int i = 0; i < 10; i++) yield return null;
        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
        if (!File.Exists(Shot("0")) || !File.Exists(Shot("50"))) Assert.Fail("no picture (log " + Report + ")");
        Assert.Pass("pictures at " + Folder + Tag + "_*.png");
    }

    static IEnumerator BrushTo(HairyBallBrush brush, HairyBallGoal goal, WarpLevel level, BallBackdropWarp warp, float target)
    {
        if (brush != null && goal != null)
        {
            float radius = 0.3f;
            try
            {
                object s = goal.Settings;
                FieldInfo f = s != null ? s.GetType().GetField("brushRadius", Any) : null;
                if (f != null) radius = (float)f.GetValue(s);
            }
            catch (Exception) { }
            Vector3 tail = goal.TailDirection;
            brush.enabled = false;
            int drags = 0, lastRegion = -1, repeats = 0;
            object spillSettings = goal.Settings;
            FieldInfo spillField = spillSettings != null ? spillSettings.GetType().GetField("combSpill", Any) : null;
            bool spillWas = spillField != null && (bool)spillField.GetValue(spillSettings);
            Append("combSpill field " + (spillField != null) + " value " + spillWas + " target " + target.ToString("0.00"));
            for (int round = 0; round < 2; round++)
            {
            if (round == 1)
            {
                // 번짐이 켜져 봇이 클리어에 못 닿을 때만, 시험 안에서만 번짐을 끄고 다시 빗는다.
                if (target <= 1f || goal.IsCleared || spillField == null) break;
                Append("spill on: not cleared after " + drags + " drags, Achievement " + goal.Achievement.ToString("0.000") + "; combSpill = false for the clear only");
                spillField.SetValue(spillSettings, false);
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
                if (drags % 4 == 0)
                {
                    int frame = Time.frameCount;
                    double from = EditorApplication.timeSinceStartup;
                    do { yield return null; } while (Time.frameCount == frame && EditorApplication.timeSinceStartup - from < 2);
                }
                if (drags % 20 == 0) Append("brushing: drags " + drags + " Achievement " + goal.Achievement.ToString("0.000"));
            }
            }
            if (spillField != null) spillField.SetValue(spillSettings, spillWas);
            brush.enabled = true;
            Append("brushed: drags " + drags + " brushRadius " + radius.ToString("0.000") + " Achievement " + goal.Achievement.ToString("0.000") + " IsCleared " + goal.IsCleared);
            // 일그러짐이 따라오게 왜곡 층을 1초어치 돌리고 배경 재질에 값을 한 번 민다. PlayerHealth 는 건드리지 않는다.
            if (level != null)
            {
                level.MarkTouched();
                for (int i = 0; i < 30; i++) level.Step(1f / 30f, goal.Achievement, goal.IsCleared);
            }
            if (warp != null) warp.Push(1f);
            for (int i = 0; i < 6; i++) yield return null;
            if (warp != null) warp.Push(1f);
            yield return null;
        }
    }
}
