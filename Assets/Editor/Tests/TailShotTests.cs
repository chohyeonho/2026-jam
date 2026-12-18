// 주문 280의 temp 확인. 임시 가지(ttail)에만 둔다. develop에 합치지 않는다.
// EditMode [UnityTest] 안에서 BallCatSandbox 를 열어 Play 에 들어가, 꼬리 자리가 화면 옆 테두리 쪽에 오게 공을 돌린 뒤
// 달성도 절반쯤(half), 정리 끝(full), 꼬리를 가까이 당긴 것(close) 세 장을 화면 최종 그림으로 찍고 나온다.
// 방식은 origin/tshot3 의 Assets/Editor/Tests/OrderShotTests.cs (f83576c, 그 앞 origin/tshot2 의 e27bd03)를 따랐고, 빗질은 TailGatherTests 의 봇(다음 구역을 꼬리 쪽으로 30도 끌기)을 따랐다.
// 부르는 줄: unity-test <worktree> EditMode TailShotTests TestName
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

public class TailShotTests
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "꼬리털";
    const string CatScenePath = "Assets/Scenes/BallCatSandbox.unity";
    const int DragCap = 700;
    const float DragHalfDegrees = 15f;
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    static string Report => Folder + Tag + "_look.txt";
    static string Shot(string name) => Folder + Tag + "_" + name + ".png";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static float BrushRadius(HairyBallGoal goal)
    {
        try
        {
            object s = goal.Settings;
            FieldInfo f = s != null ? s.GetType().GetField("brushRadius", Any) : null;
            if (f != null) return (float)f.GetValue(s);
        }
        catch (Exception) { }
        return 0.3f;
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

    class Bot
    {
        public int drags, lastRegion = -1, repeats;
    }

    // reached 가 참이 되거나 한도에 닿을 때까지, 프레임마다 다음 구역을 한 번 끌고 한 프레임을 넘긴다.
    static IEnumerator BrushUntil(Bot bot, HairyBallBrush brush, HairyBallGoal goal, Func<bool> reached, string name)
    {
        float radius = BrushRadius(goal);
        Vector3 tail = goal.TailDirection;
        int logged = bot.drags;
        brush.enabled = false;
        while (!reached() && bot.drags < DragCap)
        {
            if (!goal.TryGetNextRegion(out Vector3 center)) { Append(name + " no next region"); break; }
            bot.repeats = goal.NextRegion == bot.lastRegion ? bot.repeats + 1 : 0;
            bot.lastRegion = goal.NextRegion;
            float theta = Vector3.Angle(center, tail);
            Vector3 side = Vector3.Cross(tail, Vector3.up).normalized;
            Vector3 other = Vector3.Cross(tail, side).normalized;
            float phi = Mathf.Atan2(Vector3.Dot(center, other), Vector3.Dot(center, side)) * Mathf.Rad2Deg;
            float shift = bot.repeats % 3 == 1 ? 10f : bot.repeats % 3 == 2 ? -10f : 0f;
            phi += shift / Mathf.Max(Mathf.Sin(theta * Mathf.Deg2Rad), 0.2f);
            Drag(brush, goal, radius, theta + DragHalfDegrees, theta - DragHalfDegrees, phi);
            bot.drags++;
            int frame = Time.frameCount;
            double from = EditorApplication.timeSinceStartup;
            do { yield return null; } while (Time.frameCount == frame && EditorApplication.timeSinceStartup - from < 2);
            if (bot.drags - logged >= 25)
            {
                logged = bot.drags;
                Append(name + " brushing: drags " + bot.drags + " Achievement " + goal.Achievement.ToString("0.000") + " IsCleared " + goal.IsCleared);
            }
        }
        brush.enabled = true;
        Append(name + " brush end: drags " + bot.drags + " Achievement " + goal.Achievement.ToString("0.000") + " IsCleared " + goal.IsCleared + " reached " + reached() + (bot.drags >= DragCap ? " (drag cap hit)" : ""));
    }

    static IEnumerator Wait(double seconds, int frames)
    {
        double t = EditorApplication.timeSinceStartup;
        int f = Time.frameCount;
        while (EditorApplication.timeSinceStartup - t < seconds || Time.frameCount - f < frames)
        {
            if (EditorApplication.timeSinceStartup - t > 60) break;
            yield return null;
        }
    }

    static IEnumerator Take(string name, HairyBallGoal goal)
    {
        Look(name, goal);
        if (File.Exists(Shot(name))) File.Delete(Shot(name));
        ScreenCapture.CaptureScreenshot(Shot(name));
        for (int i = 0; i < 300 && !File.Exists(Shot(name)); i++) yield return null;
        Append("shot " + name + ": exists " + File.Exists(Shot(name)) + " frame " + Time.frameCount + " Screen " + Screen.width + "x" + Screen.height);
        for (int i = 0; i < 6; i++) yield return null;
    }

    // 찍을 때의 달성도, 꼬리 길이, 올 수와 꼬리 털 칸 값을 적는다.
    static void Look(string when, HairyBallGoal goal)
    {
        try
        {
            Append(when + " goal: Achievement " + goal.Achievement.ToString("0.000") + " IsCleared " + goal.IsCleared + " TailShown " + goal.TailShown.ToString("0.000"));
            BallCatParts parts = UnityEngine.Object.FindFirstObjectByType<BallCatParts>();
            if (parts == null) { Append(when + " BallCatParts: none"); return; }
            Append(when + " BallCatParts: TailScale " + parts.TailScale.ToString("0.000") + " IsTailShown " + parts.IsTailShown + " Tail " + (parts.Tail != null) + " TailFur " + (parts.TailFur != null));
            if (parts.Tail != null)
            {
                var r = parts.Tail.GetComponent<MeshRenderer>();
                Append(when + " Cat Tail: renderer enabled " + (r != null && r.enabled) + " material " + (r != null && r.sharedMaterial != null ? r.sharedMaterial.name + " / " + r.sharedMaterial.shader.name : "none") + " bounds " + (r != null ? r.bounds.ToString() : "-"));
            }
            if (parts.TailFur != null)
            {
                var r = parts.TailFur.GetComponent<MeshRenderer>();
                var mf = parts.TailFur.GetComponent<MeshFilter>();
                Mesh m = mf != null ? mf.sharedMesh : null;
                int per = 0;
                FieldInfo pf = typeof(TailFurLogic).GetField("VertsPerStrand", Any);
                if (pf != null) per = Convert.ToInt32(pf.GetValue(null));
                Append(when + " Cat Tail Fur: renderer enabled " + (r != null && r.enabled) + " material " + (r != null && r.sharedMaterial != null ? r.sharedMaterial.name + " / " + r.sharedMaterial.shader.name : "none")
                    + " vertices " + (m != null ? m.vertexCount : 0) + " VertsPerStrand " + per + " strands " + (m != null && per > 0 ? m.vertexCount / per : -1) + " bounds " + (r != null ? r.bounds.ToString() : "-"));
            }
            object s = goal.Settings;
            if (s != null)
            {
                string values = "";
                foreach (FieldInfo f in s.GetType().GetFields(Any))
                    if (f.Name.StartsWith("tailFur")) values += " " + f.Name + "=" + f.GetValue(s);
                Append(when + " settings:" + values);
            }
        }
        catch (Exception e) { Append(when + " look exception: " + e.Message); }
    }

    [UnityTest]
    public IEnumerator TailShots()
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
        IEnumerator e = Wait(1, 15);
        while (e.MoveNext()) yield return null;

        CombCursor cursor = UnityEngine.Object.FindFirstObjectByType<CombCursor>();
        HairyBallBrush brush = cursor != null ? cursor.Brush : UnityEngine.Object.FindFirstObjectByType<HairyBallBrush>();
        HairyBallGoal goal = UnityEngine.Object.FindFirstObjectByType<HairyBallGoal>();
        OrbitCamera orbit = UnityEngine.Object.FindFirstObjectByType<OrbitCamera>();
        Append("cursor=" + (cursor != null) + " brush=" + (brush != null) + " goal=" + (goal != null) + " orbit=" + (orbit != null));
        // 체력이 0이 되어 실패를 부르지 않게 체력 층을 끈다.
        foreach (PlayerHealth h in UnityEngine.Object.FindObjectsByType<PlayerHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None)) h.enabled = false;

        if (brush != null && goal != null)
        {
            // 빗은 화면 왼쪽 위 구석에 세워 둔다. 꼬리는 오른쪽으로 보낸다.
            if (cursor != null)
            {
                Vector2 rest = new Vector2(Screen.width * 0.08f, Screen.height * 0.85f);
                cursor.PlaceForCheck(rest, Vector2.zero);
                cursor.PinnedScreenPosition = rest;
            }
            // 꼬리 자리가 카메라에서 보아 오른쪽 테두리 쪽(조금 아래, 조금 앞)에 오게 공을 돌린다.
            Transform ball = goal.transform;
            Transform cam = orbit != null ? orbit.transform : Camera.main.transform;
            Vector3 now = ball.TransformDirection(goal.TailDirection).normalized;
            Vector3 wanted = (cam.right * 0.85f - cam.up * 0.3f - cam.forward * 0.4f).normalized;
            ball.rotation = Quaternion.FromToRotation(now, wanted) * ball.rotation;
            Append("ball turned: tail world " + ball.TransformDirection(goal.TailDirection).normalized + " wanted " + wanted);
            e = Wait(0.3, 6);
            while (e.MoveNext()) yield return null;

            var bot = new Bot();
            e = BrushUntil(bot, brush, goal, () => goal.Achievement >= 0.48f || goal.IsCleared, "half");
            while (e.MoveNext()) yield return null;
            e = Wait(2.5, 60);
            while (e.MoveNext()) yield return null;
            e = Take("half", goal);
            while (e.MoveNext()) yield return null;

            e = BrushUntil(bot, brush, goal, () => goal.IsCleared, "full");
            while (e.MoveNext()) yield return null;
            e = Wait(3.5, 90);
            while (e.MoveNext()) yield return null;
            e = Take("full", goal);
            while (e.MoveNext()) yield return null;

            // 꼬리를 가까이: 카메라 따라가기를 끄고 꼬리 가운데 앞으로 당긴다.
            BallCatParts parts = UnityEngine.Object.FindFirstObjectByType<BallCatParts>();
            if (parts != null && parts.Tail != null)
            {
                var r = parts.Tail.GetComponent<MeshRenderer>();
                Bounds bounds = r.bounds;
                if (parts.TailFur != null) bounds.Encapsulate(parts.TailFur.GetComponent<MeshRenderer>().bounds);
                if (orbit != null) orbit.enabled = false;
                float away = Mathf.Max(1.3f, bounds.extents.magnitude * 2.6f);
                cam.position = bounds.center - cam.forward * away;
                Append("close: tail bounds " + bounds + " camera away " + away.ToString("0.00"));
                e = Wait(0.5, 10);
                while (e.MoveNext()) yield return null;
                e = Take("close", goal);
                while (e.MoveNext()) yield return null;
            }
            else Append("close: no tail");
        }
        else Append("missing brush or goal");

        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);

        string missing = "";
        foreach (string name in new[] { "half", "full", "close" })
        {
            if (!File.Exists(Shot(name))) missing += " " + Shot(name);
            else Append(name + " file " + new FileInfo(Shot(name)).Length + " bytes");
        }
        if (missing.Length > 0) Assert.Fail("no picture:" + missing + " (log " + Report + ")");
        Assert.Pass("three pictures at " + Folder + Tag + "_*.png");
    }
}
