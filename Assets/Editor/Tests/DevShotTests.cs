// 주문 289의 temp 확인. 임시 가지(tshot4)에만 둔다. develop에 합치지 않는다. 출처: origin/tshot2 의 e27bd03 → tshot3(f83576c) → tshot4.
// shot4: BallCatSandbox 를 먼저 찍는다(cat_before, cat_half, cat_done). 빗질은 goal.TryGetNextRegion 이 주는 구역을 꼬리 쪽으로 30도씩 끈다.
// EditMode [UnityTest] 안에서 HairyBallSandbox 를 열어 Play 에 들어가, 빗기 전(before), 달성도 0.45~0.55(half), 정리 끝(done) 세 장을
// 화면 최종 그림(HUD 와 빗까지)으로 찍고 나온다. BallCatSandbox 는 처음 화면(cat)과 달성도 절반쯤(cat_half)을 찍는다.
// 빗질은 꼬리 자리에서 먼 곳부터 꼬리 쪽으로 brush.Stroke 를 되풀이하고, 횟수가 아니라 HairyBallGoal.Achievement 로 멈춘다.
// 부르는 줄: unity-test <worktree> EditMode OrderShotTests TestName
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

// 주문 284의 temp 확인(tdev0245). develop 그대로의 화면을 찍는다. 합치지 않는다.
// 출처: StrokeShots 는 origin/tcmp-c 3ed1052 의 OrderShotTests.cs, CatShots 는 origin/tshot4 89052a6 의 OrderShotTests.cs, 꼬리를 옆으로 돌리는 것은 origin/ttail c166efb 의 TailShotTests.cs.
// 부르는 줄: unity-test <worktree> EditMode DevShotTests TestName
public class DevShotTests
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "얼굴";
    const float CloseDistance = 2.9f;
    const int Passes = 6;
    const int PassFrames = 30;
    static string V(Vector2 v) => "(" + v.x.ToString("0.0") + ", " + v.y.ToString("0.0") + ")";
    const int DragCap = 400;
    static Comber current;
    const string CatScenePath = "Assets/Scenes/BallCatSandbox.unity";
    const string ScenePath = "Assets/Scenes/HairyBallSandbox.unity";
    const int StrokeCap = 4000;
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    static string Report => Folder + Tag + "_look.txt";
    static string Shot(string name) => Folder + Tag + "_" + name + ".png";

    // 꼬리 자리에서 먼 곳(정반대 쪽)부터 꼬리 쪽으로 자오선을 따라 한 번씩 빗는다. 자오선은 황금각으로 돌려 가며 고른다.
    class Comber
    {
        public HairyBallBrush brush;
        public HairyBallGoal goal;
        public int strokes;
        Vector3 tail, a, b;
        float step = 0.1f, theta, phi;
        int meridian;
        FieldInfo draggingField, lastLocalField;

        public Comber(HairyBallBrush brush, HairyBallGoal goal)
        {
            this.brush = brush;
            this.goal = goal;
            tail = goal.TailDirection.normalized;
            a = Vector3.Cross(tail, Mathf.Abs(tail.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            b = Vector3.Cross(tail, a).normalized;
            float radius = 0.3f;
            try
            {
                object s = goal.Settings;
                FieldInfo f = s != null ? s.GetType().GetField("brushRadius", Any) : null;
                if (f != null) radius = (float)f.GetValue(s);
            }
            catch (Exception) { }
            step = Mathf.Clamp(radius * 0.5f, 0.03f, 0.3f);
            draggingField = typeof(HairyBallBrush).GetField("dragging", Any);
            lastLocalField = typeof(HairyBallBrush).GetField("lastLocal", Any);
            Append("comber: tail " + tail + " brushRadius " + radius.ToString("0.000") + " step " + step.ToString("0.000"));
            StartMeridian();
        }

        void StartMeridian()
        {
            phi = meridian * 137.508f * Mathf.Deg2Rad;
            theta = 172f * Mathf.Deg2Rad;
            meridian++;
        }

        Vector3 At(float t) => (Mathf.Cos(t) * tail + Mathf.Sin(t) * (Mathf.Cos(phi) * a + Mathf.Sin(phi) * b)).normalized;

        public void StrokeOnce()
        {
            float next = theta - step;
            if (next < 5f * Mathf.Deg2Rad) { StartMeridian(); next = theta - step; }
            Vector3 from = At(theta), to = At(next);
            brush.Stroke(from, to);
            theta = next;
            strokes++;
            if (lastLocalField != null) lastLocalField.SetValue(brush, to);
            if (draggingField != null) draggingField.SetValue(brush, true);
        }

        public int drags;
        int lastRegion = -1, repeats;
        float radiusUsed = 0.3f;

        Vector3 OnBall(float thetaDeg, float phiDeg)
        {
            float t = thetaDeg * Mathf.Deg2Rad, p = phiDeg * Mathf.Deg2Rad;
            return (tail * Mathf.Cos(t) + (a * Mathf.Cos(p) + b * Mathf.Sin(p)) * Mathf.Sin(t)).normalized;
        }

        // 느낌표가 가리킬 구역(goal.NextRegion)의 가운데에서 꼬리 쪽으로 30도를 끈다. TailGatherTests 의 봇(RunBot followNext)과 같은 식이다.
        public void DragOnce()
        {
            if (drags == 0)
            {
                try
                {
                    object s = goal.Settings;
                    FieldInfo f = s != null ? s.GetType().GetField("brushRadius", Any) : null;
                    if (f != null) radiusUsed = (float)f.GetValue(s);
                }
                catch (Exception) { }
            }
            if (!goal.TryGetNextRegion(out Vector3 center))
            {
                StrokeOnce();
                goal.Recount();
                drags++;
                return;
            }
            repeats = goal.NextRegion == lastRegion ? repeats + 1 : 0;
            lastRegion = goal.NextRegion;
            center = center.normalized;
            float th = Vector3.Angle(center, tail);
            float ph = Mathf.Atan2(Vector3.Dot(center, b), Vector3.Dot(center, a)) * Mathf.Rad2Deg;
            float shift = repeats % 3 == 1 ? 10f : repeats % 3 == 2 ? -10f : 0f;
            ph += shift / Mathf.Max(Mathf.Sin(th * Mathf.Deg2Rad), 0.2f);
            Vector3 p0 = OnBall(Mathf.Clamp(th + 15f, 2f, 178f), ph);
            Vector3 p1 = OnBall(Mathf.Clamp(th - 15f, 2f, 178f), ph);
            float angle = Vector3.Angle(p0, p1) * Mathf.Deg2Rad;
            int steps = Mathf.Max(1, Mathf.CeilToInt(angle / Mathf.Max(radiusUsed * 0.5f, 1e-3f)));
            Vector3 previous = p0;
            for (int i = 1; i <= steps; i++)
            {
                Vector3 cur = Vector3.Slerp(p0, p1, i / (float)steps).normalized;
                brush.Stroke(previous, cur);
                previous = cur;
            }
            strokes += steps;
            goal.Recount();
            drags++;
        }

        public void End()
        {
            if (draggingField != null) draggingField.SetValue(brush, false);
        }
    }

    // reached 가 참이 되거나 빗질 수가 한도에 닿을 때까지, 프레임마다 perFrame 번 빗고 한 프레임을 넘긴다.
    static IEnumerator BrushUntil(Comber c, Func<bool> reached, int perFrame, string name)
    {
        int logged = c.drags;
        current = c;
        c.brush.enabled = false;
        while (!reached() && c.strokes < StrokeCap && c.drags < DragCap)
        {
            for (int k = 0; k < perFrame && c.strokes < StrokeCap && !reached(); k++) c.DragOnce();
            int frame = Time.frameCount;
            double from = EditorApplication.timeSinceStartup;
            do { yield return null; } while (Time.frameCount == frame && EditorApplication.timeSinceStartup - from < 2);
            if (c.drags - logged >= 5)
            {
                logged = c.drags;
                Append(name + " brushing: drags " + c.drags + " strokes " + c.strokes + " Achievement " + c.goal.Achievement.ToString("0.000") + " NextRegion " + c.goal.NextRegion + " IsCleared " + c.goal.IsCleared);
            }
        }
        c.End();
        c.brush.enabled = true;
        Append(name + " brush end: drags " + c.drags + " strokes " + c.strokes + " Achievement " + c.goal.Achievement.ToString("0.000") + " IsCleared " + c.goal.IsCleared + " reached " + reached() + (c.strokes >= StrokeCap ? " (stroke cap hit)" : ""));
    }

    // 배경 일그러짐 세기(0.2초에 걸쳐 따라간다)와 꼬리, 털이 달성도를 따라오게 1초와 30프레임을 기다린다.
    static IEnumerator Settle()
    {
        double t = EditorApplication.timeSinceStartup;
        int f = Time.frameCount;
        while (EditorApplication.timeSinceStartup - t < 1.2 || Time.frameCount - f < 30)
        {
            if (EditorApplication.timeSinceStartup - t > 30) break;
            yield return null;
        }
    }

    // 체력이 찍는 동안 0 이 되지 않게 Update 를 끈다. 막대는 그대로 보인다.
    static void HoldHealth(string when)
    {
        foreach (PlayerHealth h in UnityEngine.Object.FindObjectsByType<PlayerHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            h.enabled = false;
            Append(when + " PlayerHealth Update held off: Health " + h.Health.ToString("0.00") + " Fraction " + h.Fraction.ToString("0.000"));
        }
    }

    // 막대가 조금 준 모습이 되게, 지금의 왜곡 정도로 체력의 4분의 1쯤이 줄 만큼만 시간을 보낸다.
    static void DrainSome(string when)
    {
        try
        {
            WarpLevel warp = UnityEngine.Object.FindFirstObjectByType<WarpLevel>();
            HairyBallGoal goal = UnityEngine.Object.FindFirstObjectByType<HairyBallGoal>();
            HairyBallSettings s = goal != null ? goal.Settings : null;
            foreach (PlayerHealth h in UnityEngine.Object.FindObjectsByType<PlayerHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (warp == null || s == null) { Append(when + " drain some: no warp or settings"); continue; }
                float level = Mathf.Max(warp.Level, 0.01f);
                float seconds = Mathf.Min(20f, 0.25f * s.playerHealthTotal / Mathf.Max(s.warpDrainPerSecond * level, 1e-4f));
                h.Step(seconds, warp.Level, false);
                Append(when + " drain some: stepped " + seconds.ToString("0.00") + "s at Level " + warp.Level.ToString("0.000") + " (warpDrainPerSecond " + s.warpDrainPerSecond + " playerHealthTotal " + s.playerHealthTotal + ") Health now " + h.Health.ToString("0.00") + " Fraction " + h.Fraction.ToString("0.000"));
            }
        }
        catch (Exception ex) { Append(when + " drain some exception: " + ex.Message); }
    }

    // 왜곡 정도가 곡선 값(Raw)을 따라오지 못했으면 1초어치를 더 보내고 배경 재질에 한 번 밀어 넣는다. 털을 건드린 것으로 안 쳐졌으면 그 사실을 적고 친다.
    static void WarpCatchUp(string when, bool brushed)
    {
        try
        {
            foreach (WarpLevel l in UnityEngine.Object.FindObjectsByType<WarpLevel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Append(when + " warp before catch up: Level " + l.Level.ToString("0.000") + " Raw " + l.Raw.ToString("0.000") + " Touched " + l.Touched);
                if (brushed && !l.Touched)
                {
                    l.MarkTouched();
                    Append(when + " warp: Touched was false after brushing (the field's Changed did not mark it), so the test called MarkTouched");
                }
                l.Tick(0f);
                if (Mathf.Abs(l.Level - l.Raw) > 0.02f)
                {
                    for (int i = 0; i < 10; i++) l.Tick(0.1f);
                    Append(when + " warp: Level was behind Raw, the test stepped 1s more: Level " + l.Level.ToString("0.000") + " Raw " + l.Raw.ToString("0.000"));
                }
            }
            foreach (BallBackdropWarp w in UnityEngine.Object.FindObjectsByType<BallBackdropWarp>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                w.Push(0f);
                Append(when + " backdrop warp pushed: Level " + w.Level.ToString("0.000") + " ReadsWarpLevel " + w.ReadsWarpLevel);
            }
        }
        catch (Exception ex) { Append(when + " warp catch up exception: " + ex.Message); }
    }

    // 꼬리가 달성도만큼 따라 자랄 때까지(길어야 4초) 기다린다.
    static IEnumerator SettleTail(HairyBallGoal goal)
    {
        double t = EditorApplication.timeSinceStartup;
        while (goal != null && goal.TailShown < goal.Achievement - 0.02f && EditorApplication.timeSinceStartup - t < 4) yield return null;
    }

    static IEnumerator Take(string name)
    {
        LookStage(name);
        try { if (File.Exists(Shot(name))) File.Delete(Shot(name)); } catch (Exception) { }
        ScreenCapture.CaptureScreenshot(Shot(name));
        for (int i = 0; i < 300 && !File.Exists(Shot(name)); i++) yield return null;
        Append("shot " + name + ": exists " + File.Exists(Shot(name)) + " frame " + Time.frameCount);
        for (int i = 0; i < 6; i++) yield return null;
    }

    static IEnumerator EnterAndWait(string name)
    {
        double t0 = EditorApplication.timeSinceStartup;
        int f0 = Time.frameCount;
        while (EditorApplication.timeSinceStartup - t0 < 1 || Time.frameCount - f0 < 15)
        {
            if (EditorApplication.timeSinceStartup - t0 > 60) { Append(name + " frames do not advance: " + (Time.frameCount - f0)); break; }
            yield return null;
        }
        Append(name + " waited " + (EditorApplication.timeSinceStartup - t0).ToString("0.00") + "s frames " + (Time.frameCount - f0) + " Screen " + Screen.width + "x" + Screen.height);
    }

    [UnityTest]
    [Ignore("shot4 의 달성도 구도, dev0245 에서는 돌리지 않는다")] public IEnumerator OldAchievementShotsNotRun()
    {
        // 도메인이 다시 실린 뒤 틀이 이 앞부분을 다시 돌려도 Play 안에서는 장면을 다시 열지 않는다.
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Append("begin " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Append("opened " + SceneManager.GetActiveScene().path);
        }
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Append("in play: isPlaying=" + EditorApplication.isPlaying + " active scene " + SceneManager.GetActiveScene().name);
        IEnumerator e = EnterAndWait("ball");
        while (e.MoveNext()) yield return null;

        CombCursor cursor = UnityEngine.Object.FindFirstObjectByType<CombCursor>();
        HairyBallBrush brush = cursor != null ? cursor.Brush : UnityEngine.Object.FindFirstObjectByType<HairyBallBrush>();
        HairyBallGoal goal = UnityEngine.Object.FindFirstObjectByType<HairyBallGoal>();
        Append("cursor=" + (cursor != null) + " brush=" + (brush != null) + " goal=" + (goal != null));
        LookAround();

        if (brush != null && goal != null)
        {
            current = null;
            HoldHealth("ball");
            PlaceComb(cursor, brush);
            for (int i = 0; i < 4; i++) yield return null;
            e = Take("before");
            while (e.MoveNext()) yield return null;

            var comber = new Comber(brush, goal);
            e = BrushUntil(comber, () => goal.Achievement >= 0.45f || goal.IsCleared, 1, "half");
            while (e.MoveNext()) yield return null;
            PlaceComb(cursor, brush);
            e = Settle();
            while (e.MoveNext()) yield return null;
            e = SettleTail(goal);
            while (e.MoveNext()) yield return null;
            WarpCatchUp("half", true);
            DrainSome("half");
            yield return null;
            yield return null;
            e = Take("half");
            while (e.MoveNext()) yield return null;

            e = BrushUntil(comber, () => goal.IsCleared, 1, "done");
            while (e.MoveNext()) yield return null;
            PlaceComb(cursor, brush);
            e = Settle();
            while (e.MoveNext()) yield return null;
            LookAround();
            e = Take("done");
            while (e.MoveNext()) yield return null;
        }
        else Append("missing brush or goal");

        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);

        string missing = "";
        foreach (string name in new[] { "before", "half", "done" })
        {
            if (!File.Exists(Shot(name))) missing += " " + Shot(name);
            else Append(name + " file " + new FileInfo(Shot(name)).Length + " bytes");
        }
        if (missing.Length > 0) Assert.Fail("no picture:" + missing + " (log " + Report + ")");
        Assert.Pass("three pictures at " + Folder + Tag + "_*.png");
    }

    // (가) 기준과 같은 구도: 빗기 전, 오른쪽 절반을 세로 줄로 빗은 뒤, 그 상태를 거리 2.9 로 당긴 것. origin/tcmp-c 3ed1052 그대로.
    [UnityTest]
    public IEnumerator StrokeShots()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Append("begin " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Append("opened " + SceneManager.GetActiveScene().path);
        }
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Append("in play: isPlaying=" + EditorApplication.isPlaying + " active scene " + SceneManager.GetActiveScene().name);
        current = null;

        double t0 = EditorApplication.timeSinceStartup;
        int f0 = Time.frameCount;
        while (EditorApplication.timeSinceStartup - t0 < 1 || Time.frameCount - f0 < 15)
        {
            if (EditorApplication.timeSinceStartup - t0 > 60) { Append("frames do not advance: " + (Time.frameCount - f0)); break; }
            yield return null;
        }
        Append("waited " + (EditorApplication.timeSinceStartup - t0).ToString("0.00") + "s frames " + (Time.frameCount - f0));

        CombCursor cursor = UnityEngine.Object.FindFirstObjectByType<CombCursor>();
        HairyBallBrush brush = cursor != null ? cursor.Brush : null;
        Camera cam = brush != null ? CombCursor.ViewCamera(brush) : null;
        DirectionStrokeLayer layer = UnityEngine.Object.FindFirstObjectByType<DirectionStrokeLayer>();
        Append("cursor=" + (cursor != null) + " brush=" + (brush != null) + " camera=" + (cam != null) + " layer=" + (layer != null) + " Screen " + Screen.width + "x" + Screen.height);
        Func<string> mess = () => layer != null ? "AverageMess " + layer.AverageMess.ToString("0.000") + " strokes " + layer.Count + " shader " + layer.ShaderName : "no stroke layer";
        LookAround();

        if (cursor != null && brush != null && cam != null)
        {
            BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            FieldInfo draggingField = typeof(HairyBallBrush).GetField("dragging", flags);
            FieldInfo lastLocalField = typeof(HairyBallBrush).GetField("lastLocal", flags);
            FieldInfo f = typeof(HairyBallBrush).GetField("field", flags);
            var sphere = f != null ? f.GetValue(brush) as Component : null;
            Transform fieldTransform = layer != null && layer.Field != null ? layer.Field.transform : (sphere != null ? sphere.transform : brush.transform);
            Append("dragging field=" + (draggingField != null) + " lastLocal field=" + (lastLocalField != null) + " field transform " + fieldTransform.name);
            Vector3 c = cam.WorldToScreenPoint(CombCursor.BallCenter(brush));
            Vector2 center = new Vector2(c.x, c.y);
            float diameter = CombCursor.BallScreenDiameter(brush);
            Append("camera pixels " + cam.pixelWidth + "x" + cam.pixelHeight + " ball center " + V(center) + " ball diameter " + diameter.ToString("0.0")
                + " diameter/screen height " + (diameter / Mathf.Max(Screen.height, 1)).ToString("0.000"));

            Vector2 rest = center + new Vector2(diameter * 0.62f, diameter * 0.3f);
            cursor.PlaceForCheck(rest, Vector2.zero);
            for (int i = 0; i < 4; i++) yield return null;

            Append("before: " + mess());
            IEnumerator e = Take("before");
            while (e.MoveNext()) yield return null;

            int hits = 0, misses = 0;
            bool hasPrevious = false;
            Vector3 previous = Vector3.zero;
            brush.enabled = false;
            int total = Passes * PassFrames;
            for (int i = 0; i < total; i++)
            {
                int pass = i / PassFrames;
                float u = (i % PassFrames) / (float)(PassFrames - 1);
                float x = Mathf.Lerp(0.06f, 0.44f, pass / (float)(Passes - 1));
                float half = Mathf.Sqrt(Mathf.Max(0f, 0.25f - x * x)) * 0.85f;
                float y = Mathf.Lerp(half, -half, pass % 2 == 0 ? u : 1f - u);
                Vector2 at = center + new Vector2(x * diameter, y * diameter);
                cursor.PinnedScreenPosition = at;
                if (i % PassFrames == 0) hasPrevious = false;
                Ray ray = cam.ScreenPointToRay(new Vector3(at.x, at.y, 0f));
                if (Physics.Raycast(ray, out RaycastHit hit, 100f) && fieldTransform.InverseTransformPoint(hit.point).sqrMagnitude >= 1e-12f)
                {
                    Vector3 local = fieldTransform.InverseTransformPoint(hit.point).normalized;
                    hits++;
                    if (hasPrevious) brush.Stroke(previous, local);
                    previous = local;
                    hasPrevious = true;
                    if (lastLocalField != null) lastLocalField.SetValue(brush, local);
                    if (draggingField != null) draggingField.SetValue(brush, true);
                    if (i % 30 == 0) Append("half move " + i + " pass " + pass + " at " + V(at) + " hit " + hit.collider.name + " IsCombing " + brush.IsCombing + " " + mess());
                }
                else misses++;
                int frame = Time.frameCount;
                double waitFrom = EditorApplication.timeSinceStartup;
                do { yield return null; } while (Time.frameCount == frame && EditorApplication.timeSinceStartup - waitFrom < 2);
            }
            if (draggingField != null) draggingField.SetValue(brush, false);
            MethodInfo endStroke = typeof(HairyBallBrush).GetMethod("EndStroke", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (endStroke != null) endStroke.Invoke(brush, null);
            brush.enabled = true;
            cursor.PinnedScreenPosition = rest;
            Append("half comb end: hits " + hits + " misses " + misses + " " + mess());

            double t1 = EditorApplication.timeSinceStartup;
            while (EditorApplication.timeSinceStartup - t1 < 0.5) yield return null;
            for (int i = 0; i < 4; i++) yield return null;
            Append("half: " + mess() + " hits " + hits + " misses " + misses);
            e = Take("half");
            while (e.MoveNext()) yield return null;

            MonoBehaviour orbit = null;
            foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (m != null && m.GetType().Name == "OrbitCamera") orbit = m;
            FieldInfo distanceField = orbit != null ? orbit.GetType().GetField("distance", flags) : null;
            if (distanceField != null)
            {
                Append("close: OrbitCamera distance " + distanceField.GetValue(orbit) + " -> " + CloseDistance);
                distanceField.SetValue(orbit, CloseDistance);
            }
            else
            {
                Vector3 ballWorld = CombCursor.BallCenter(brush);
                Vector3 dir = (cam.transform.position - ballWorld).normalized;
                cam.transform.position = ballWorld + dir * CloseDistance;
                Append("close: no OrbitCamera distance field, moved camera itself");
            }
            Vector2 corner = new Vector2(Screen.width * 0.96f, Screen.height * 0.94f);
            cursor.PlaceForCheck(corner, Vector2.zero);
            cursor.PinnedScreenPosition = corner;
            double t2 = EditorApplication.timeSinceStartup;
            while (EditorApplication.timeSinceStartup - t2 < 0.5) yield return null;
            for (int i = 0; i < 4; i++) yield return null;
            float closeDiameter = CombCursor.BallScreenDiameter(brush);
            Append("close: " + mess() + " ball diameter " + closeDiameter.ToString("0.0") + " diameter/screen height " + (closeDiameter / Mathf.Max(Screen.height, 1)).ToString("0.000"));
            LookAround();
            e = Take("close");
            while (e.MoveNext()) yield return null;
        }
        else Append("missing cursor, brush or camera");

        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);

        string missing = "";
        foreach (string name in new[] { "before", "half", "close" })
        {
            if (!File.Exists(Shot(name))) missing += " " + Shot(name);
            else Append(name + " file " + new FileInfo(Shot(name)).Length + " bytes");
        }
        if (missing.Length > 0) Assert.Fail("no picture:" + missing + " (log " + Report + ")");
        Assert.Pass("three pictures at " + Folder + Tag + "_*.png");
    }

    // (나) 주문 284: BallCatSandbox 의 달성도 0(cat_0), 절반쯤(cat_50), 클리어(cat_100), 클리어에서 공을 돌려 꼬리를 옆으로(cat_tail).
    [UnityTest]
    public IEnumerator CatShots()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Append("cat begin " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            EditorSceneManager.OpenScene(CatScenePath, OpenSceneMode.Single);
            Append("cat opened " + SceneManager.GetActiveScene().path);
        }
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Append("cat in play: isPlaying=" + EditorApplication.isPlaying + " active scene " + SceneManager.GetActiveScene().name);
        IEnumerator e = EnterAndWait("cat");
        while (e.MoveNext()) yield return null;

        CombCursor cursor = UnityEngine.Object.FindFirstObjectByType<CombCursor>();
        HairyBallBrush brush = cursor != null ? cursor.Brush : UnityEngine.Object.FindFirstObjectByType<HairyBallBrush>();
        HairyBallGoal goal = UnityEngine.Object.FindFirstObjectByType<HairyBallGoal>();
        Append("cat cursor=" + (cursor != null) + " brush=" + (brush != null) + " goal=" + (goal != null));
        current = null;
        HoldHealth("cat");
        // 빗은 오른쪽 아래에 세워 둔다. 오른쪽 위의 체력 막대와 공을 가리지 않는다.
        Vector2 rest = new Vector2(Screen.width * 0.9f, Screen.height * 0.16f);
        if (cursor != null) cursor.PlaceForCheck(rest, Vector2.zero);
        for (int i = 0; i < 4; i++) yield return null;
        LookAround();
        WarpCatchUp("cat_0", false);
        yield return null;
        e = Take("cat_0");
        while (e.MoveNext()) yield return null;

        if (brush != null && goal != null)
        {
            var comber = new Comber(brush, goal);
            e = BrushUntil(comber, () => goal.Achievement >= 0.45f || goal.IsCleared, 1, "cat_50");
            while (e.MoveNext()) yield return null;
            if (cursor != null) cursor.PlaceForCheck(rest, Vector2.zero);
            e = Settle();
            while (e.MoveNext()) yield return null;
            e = SettleTail(goal);
            while (e.MoveNext()) yield return null;
            WarpCatchUp("cat_50", true);
            DrainSome("cat_50");
            yield return null;
            yield return null;
            e = Take("cat_50");
            while (e.MoveNext()) yield return null;

            e = BrushUntil(comber, () => goal.IsCleared, 1, "cat_100");
            while (e.MoveNext()) yield return null;
            if (cursor != null) cursor.PlaceForCheck(rest, Vector2.zero);
            e = Settle();
            while (e.MoveNext()) yield return null;
            e = SettleTail(goal);
            while (e.MoveNext()) yield return null;
            WarpCatchUp("cat_100", true);
            yield return null;
            yield return null;
            LookAround();
            e = Take("cat_100");
            while (e.MoveNext()) yield return null;

            // 클리어 그대로 공을 돌려 꼬리 자리가 카메라에서 보아 오른쪽 테두리 쪽(조금 아래, 조금 앞)에 오게 한다. origin/ttail c166efb 의 방식.
            {
                if (cursor != null)
                {
                    Vector2 corner = new Vector2(Screen.width * 0.08f, Screen.height * 0.16f);
                    cursor.PlaceForCheck(corner, Vector2.zero);
                    cursor.PinnedScreenPosition = corner;
                }
                Transform ball = goal.transform;
                OrbitCamera orbit = UnityEngine.Object.FindFirstObjectByType<OrbitCamera>();
                Transform camT = orbit != null ? orbit.transform : Camera.main.transform;
                Vector3 now = ball.TransformDirection(goal.TailDirection).normalized;
                Vector3 wanted = (camT.right * 0.85f - camT.up * 0.3f - camT.forward * 0.4f).normalized;
                ball.rotation = Quaternion.FromToRotation(now, wanted) * ball.rotation;
                Append("cat_tail ball turned: tail world " + ball.TransformDirection(goal.TailDirection).normalized + " wanted " + wanted + " orbit=" + (orbit != null));
            }
            e = Settle();
            while (e.MoveNext()) yield return null;
            e = SettleTail(goal);
            while (e.MoveNext()) yield return null;
            LookAround();
            e = Take("cat_tail");
            while (e.MoveNext()) yield return null;
        }
        else Append("cat: missing brush or goal, no cat_half");

        yield return new ExitPlayMode();
        Append("cat back in edit mode: isPlaying=" + EditorApplication.isPlaying);
        string none = "";
        foreach (string name in new[] { "cat_0", "cat_50", "cat_100", "cat_tail" })
        {
            if (!File.Exists(Shot(name))) none += " " + Shot(name);
            else Append(name + " file " + new FileInfo(Shot(name)).Length + " bytes");
        }
        if (none.Length > 0) Assert.Fail("no picture:" + none + " (log " + Report + ")");
        Assert.Pass("cat pictures at " + Folder + Tag + "_cat_*.png");
    }

    // (다) 주문 278(tface): 얼굴이 눕지 않는지와 느낌표가 얼굴에서 떠나는지. BallCatSandbox.
    // 빗기전(처음), 빗은뒤(얼굴 자리를 가로로 쓸고, 느낌표가 가리키던 구역을 꼬리 쪽으로 빗은 뒤), 돌림90(끌기를 섞은 뒤 좌우 90도), 돌림180(꼬리 쪽).
    // 부르는 줄: unity-test <worktree> EditMode FaceShots TestName
    [UnityTest]
    public IEnumerator FaceShots()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Append("face begin " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            EditorSceneManager.OpenScene(CatScenePath, OpenSceneMode.Single);
            Append("face opened " + SceneManager.GetActiveScene().path);
        }
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Append("face in play: isPlaying=" + EditorApplication.isPlaying + " active scene " + SceneManager.GetActiveScene().name + " Screen " + Screen.width + "x" + Screen.height);
        IEnumerator e = EnterAndWait("face");
        while (e.MoveNext()) yield return null;

        CombCursor cursor = UnityEngine.Object.FindFirstObjectByType<CombCursor>();
        HairyBallBrush brush = cursor != null ? cursor.Brush : UnityEngine.Object.FindFirstObjectByType<HairyBallBrush>();
        HairyBallGoal goal = UnityEngine.Object.FindFirstObjectByType<HairyBallGoal>();
        OrbitCamera orbit = UnityEngine.Object.FindFirstObjectByType<OrbitCamera>();
        Append("face cursor=" + (cursor != null) + " brush=" + (brush != null) + " goal=" + (goal != null) + " orbit=" + (orbit != null));
        current = null;
        HoldHealth("face");
        Vector2 rest = new Vector2(Screen.width * 0.9f, Screen.height * 0.16f);
        if (cursor != null) { cursor.PlaceForCheck(rest, Vector2.zero); cursor.PinnedScreenPosition = rest; }
        for (int i = 0; i < 4; i++) yield return null;

        if (brush != null && goal != null && orbit != null)
        {
            Transform ball = goal.transform;
            Append("face ball start rotation euler " + ball.rotation.eulerAngles + " right " + ball.right + " up " + ball.up);
            int faceRegion = -1;
            for (int r = 0; r < goal.RegionCount; r++)
                if (goal.IsFaceRegion(r))
                {
                    if (faceRegion < 0) faceRegion = r;
                    Append("face region " + r + " center " + goal.RegionCenter(r).ToString("0.000") + " from tail " + Vector3.Angle(goal.RegionCenter(r), goal.TailDirection).ToString("0.0") + " share " + goal.RegionShare(r).ToString("0.000"));
                }
            FaceMark("빗기전", goal, brush);
            PureFaceShares(goal, brush, faceRegion);
            WarpCatchUp("빗기전", false);
            yield return null;
            e = Take("빗기전");
            while (e.MoveNext()) yield return null;

            // 1) 얼굴 자리를 가로로(왼쪽에서 오른쪽으로) 다섯 줄 쓴다: 한 방향으로 빗으면 얼굴 구역의 비율이 오르는가.
            brush.enabled = false;
            int marked = goal.NextRegion;
            float faceBefore = faceRegion >= 0 ? goal.RegionShare(faceRegion) : -1f;
            Vector3 face = BallFaceLogic.FaceDirection;
            for (int row = -2; row <= 2; row++)
            {
                Vector3 previous = Vector3.zero;
                for (int k = 0; k <= 12; k++)
                {
                    float x = Mathf.Lerp(-0.5f, 0.5f, k / 12f);
                    Vector3 at = new Vector3(x, face.y + row * 0.15f, -1f).normalized;
                    if (k > 0) brush.Stroke(previous, at);
                    previous = at;
                }
                yield return null;
                yield return null;
            }
            for (int i = 0; i < 6; i++) yield return null;
            Append("face straight comb (5 rows left to right): face region " + faceRegion + " share " + faceBefore.ToString("0.000") + " -> " + (faceRegion >= 0 ? goal.RegionShare(faceRegion).ToString("0.000") : "?")
                + " combed " + (faceRegion >= 0 && goal.IsRegionCombed(faceRegion)) + " NextRegion " + goal.NextRegion + " Achievement " + goal.Achievement.ToString("0.000"));

            // 2) 느낌표가 가리키던 구역을 꼬리 쪽으로 빗는다: 빗으면 느낌표가 떠나는가.
            marked = goal.NextRegion;
            float markedBefore = goal.RegionShare(marked);
            int drags = 0;
            Vector3 tail = goal.TailDirection.normalized;
            while (marked >= 0 && !goal.IsRegionCombed(marked) && drags < 60)
            {
                Vector3 c = goal.RegionCenter(marked);
                Vector3 side = Vector3.Cross(c, tail).normalized;
                Vector3 start = (Quaternion.AngleAxis(((drags % 5) - 2) * 8f, Vector3.Cross(side, c)) * (Quaternion.AngleAxis(-12f, side) * c)).normalized;
                Vector3 axis = Vector3.Cross(start, tail).normalized;
                Vector3 previous = start;
                for (int k = 1; k <= 6; k++)
                {
                    Vector3 at = (Quaternion.AngleAxis(k * 6f, axis) * start).normalized;
                    brush.Stroke(previous, at);
                    previous = at;
                }
                drags++;
                yield return null;
                yield return null;
            }
            brush.enabled = true;
            Append("face marked region " + marked + " combed toward the tail: drags " + drags + " share " + markedBefore.ToString("0.000") + " -> " + goal.RegionShare(marked).ToString("0.000")
                + " combed " + goal.IsRegionCombed(marked) + " NextRegion now " + goal.NextRegion + " (face region: " + goal.IsFaceRegion(goal.NextRegion) + ")");
            e = Settle();
            while (e.MoveNext()) yield return null;
            FaceMark("빗은뒤", goal, brush);
            WarpCatchUp("빗은뒤", true);
            yield return null;
            e = Take("빗은뒤");
            while (e.MoveNext()) yield return null;

            // 3) 위아래와 좌우 끌기를 여러 번 섞은 뒤 좌우 90도, 그다음 180도. 끌기는 OrbitCamera.Turn(픽셀)이다.
            Vector2[] mixed = { new Vector2(360f, 0f), new Vector2(0f, 200f), new Vector2(-360f, 0f), new Vector2(0f, -120f), new Vector2(150f, 90f), new Vector2(-40f, 260f), new Vector2(500f, -300f), new Vector2(-75f, 35f) };
            float worst = 0f;
            for (int round = 0; round < 4; round++)
                foreach (Vector2 d in mixed)
                {
                    orbit.Turn(d);
                    worst = Mathf.Max(worst, Mathf.Abs(ball.right.y));
                    yield return null;
                }
            Append("face after 32 mixed drags: yaw " + orbit.BallYaw.ToString("0.0") + " pitch " + orbit.BallPitch.ToString("0.0") + " ball right " + ball.right.ToString("0.000") + " up " + ball.up.ToString("0.000") + " worst |right.y| " + worst.ToString("0.00000"));
            // 끌어서 맞춘다: 좌우는 yaw 가 -90 이 되게(오른쪽으로 끈 쪽), 위아래는 pitch 가 0 이 되게. 한 픽셀에 0.25도다.
            orbit.Turn(new Vector2((orbit.BallYaw + 90f) / 0.25f, -orbit.BallPitch / 0.25f));
            Append("face turn 90: yaw " + orbit.BallYaw.ToString("0.0") + " pitch " + orbit.BallPitch.ToString("0.0") + " ball right " + ball.right.ToString("0.000") + " up " + ball.up.ToString("0.000")
                + " face world " + ball.TransformDirection(BallFaceLogic.FaceDirection).ToString("0.000"));
            e = Settle();
            while (e.MoveNext()) yield return null;
            FaceMark("돌림90", goal, brush);
            e = Take("돌림90");
            while (e.MoveNext()) yield return null;

            orbit.Turn(new Vector2(90f / 0.25f, 0f));
            Append("face turn 180: yaw " + orbit.BallYaw.ToString("0.0") + " pitch " + orbit.BallPitch.ToString("0.0") + " ball right " + ball.right.ToString("0.000") + " up " + ball.up.ToString("0.000")
                + " tail world " + ball.TransformDirection(goal.TailDirection).ToString("0.000"));
            e = Settle();
            while (e.MoveNext()) yield return null;
            FaceMark("돌림180", goal, brush);
            e = Take("돌림180");
            while (e.MoveNext()) yield return null;
        }
        else Append("face: missing brush, goal or orbit");

        yield return new ExitPlayMode();
        Append("face back in edit mode: isPlaying=" + EditorApplication.isPlaying);
        string none = "";
        foreach (string name in new[] { "빗기전", "빗은뒤", "돌림90", "돌림180" })
        {
            if (!File.Exists(Shot(name))) none += " " + Shot(name);
            else Append(name + " file " + new FileInfo(Shot(name)).Length + " bytes");
        }
        if (none.Length > 0) Assert.Fail("no picture:" + none + " (log " + Report + ")");
        Assert.Pass("face pictures at " + Folder + Tag + "_*.png");
    }

    // 느낌표가 지금 어느 구역을 가리키고 화면 어디에 있는지 적는다(공 가운데에서 공 지름 몇 배 떨어졌는지).
    static void FaceMark(string when, HairyBallGoal goal, HairyBallBrush brush)
    {
        try
        {
            SpikeExclaim x = UnityEngine.Object.FindFirstObjectByType<SpikeExclaim>();
            Camera cam = CombCursor.ViewCamera(brush);
            string at = "no mark object";
            if (x != null && cam != null)
            {
                var rect = x.transform.Find("Exclaim") as RectTransform;
                Vector3 c = cam.WorldToScreenPoint(CombCursor.BallCenter(brush));
                float diameter = Mathf.Max(1f, CombCursor.BallScreenDiameter(brush));
                if (rect != null)
                {
                    Vector2 off = (rect.anchoredPosition + rect.sizeDelta * 0.5f - new Vector2(c.x, c.y)) / diameter;
                    at = "mark center from ball center " + off.ToString("0.000") + " ball diameters (screen " + V(rect.anchoredPosition) + ")";
                }
                at += " VisibleMarks " + x.VisibleMarks + " AtRim " + x.AtRim;
                Transform ball = goal.transform;
                for (int i = 0; i < BallFaceLogic.PartCount; i++)
                {
                    Vector3 w = ball.position + ball.rotation * BallFaceLogic.BaseLocal((BallFacePart)i) * (ball.lossyScale.x * (1f + BallFaceLogic.Lift));
                    Vector3 s = cam.WorldToScreenPoint(w);
                    at += " | " + (BallFacePart)i + " " + ((new Vector2(s.x, s.y) - new Vector2(c.x, c.y)) / diameter).ToString("0.000");
                }
            }
            Append(when + " mark: NextRegion " + goal.NextRegion + " face region " + goal.IsFaceRegion(goal.NextRegion) + " share " + goal.RegionShare(goal.NextRegion).ToString("0.000") + " " + at);
        }
        catch (Exception ex) { Append(when + " mark exception: " + ex.Message); }
    }

    // 장을 건드리지 않고 셈만 한다: 공 전체의 털이 한 방향(여덟 방향)으로 누웠을 때와 얼굴 가운데에서 바깥으로 퍼졌을 때, 얼굴 구역의 '꼬리 쪽 털' 비율.
    static void PureFaceShares(HairyBallGoal goal, HairyBallBrush brush, int faceRegion)
    {
        try
        {
            FieldInfo f = typeof(HairyBallBrush).GetField("field", Any);
            var sphere = f != null ? f.GetValue(brush) as SphereField : null;
            if (sphere == null || faceRegion < 0) { Append("pure face shares: no field or no face region"); return; }
            var points = sphere.Vertices;
            HairyBallSettings s = goal.Settings;
            Vector3 tail = goal.TailDirection;
            Vector3[] centers = HairyBallGoal.BuildRegionCenters(goal.RegionCount);
            int[] regionOf = HairyBallGoal.AssignRegions(points, centers, tail, s != null ? s.gatherPoleDegrees : HairyBallGoal.DefaultPoleDegrees);
            float angle = s != null ? s.gatherAngleDegrees : HairyBallGoal.DefaultAngleDegrees;
            var shares = new float[centers.Length];
            var counts = new int[centers.Length];
            var vectors = new Vector3[points.Count];
            Vector3 face = -tail.normalized;
            Vector3 a = Vector3.Cross(face, Vector3.up).normalized, b = Vector3.Cross(face, a).normalized;
            string line = "";
            for (int k = 0; k < 8; k++)
            {
                Vector3 d = Mathf.Cos(k * Mathf.PI / 4f) * a + Mathf.Sin(k * Mathf.PI / 4f) * b;
                for (int i = 0; i < points.Count; i++) vectors[i] = Vector3.ProjectOnPlane(d, points[i]);
                HairyBallGoal.CountRegionShares(points, vectors, regionOf, tail, angle, 0.01f, shares, counts);
                line += " " + (k * 45) + "deg " + shares[faceRegion].ToString("0.00");
            }
            for (int i = 0; i < points.Count; i++) vectors[i] = Vector3.ProjectOnPlane(tail, points[i]);
            HairyBallGoal.CountRegionShares(points, vectors, regionOf, tail, angle, 0.01f, shares, counts);
            Append("pure face shares (samples in face region " + counts[faceRegion] + ", need " + (s != null ? s.gatherRegionShare : HairyBallGoal.DefaultRegionShare) + "): all hair laid one way:" + line + " | laid outward from the face centre: " + shares[faceRegion].ToString("0.00"));
        }
        catch (Exception ex) { Append("pure face shares exception: " + ex.Message); }
    }

    // 빗은 공 밖 오른쪽 위에 세워 둔다. 공을 가리지 않는다.
    static void PlaceComb(CombCursor cursor, HairyBallBrush brush)
    {
        try
        {
            if (cursor == null) return;
            Camera cam = CombCursor.ViewCamera(brush);
            if (cam == null) { cursor.PlaceForCheck(new Vector2(Screen.width * 0.88f, Screen.height * 0.82f), Vector2.zero); return; }
            Vector3 c = cam.WorldToScreenPoint(CombCursor.BallCenter(brush));
            float diameter = CombCursor.BallScreenDiameter(brush);
            Vector2 rest = new Vector2(c.x, c.y) + new Vector2(diameter * 0.62f, diameter * 0.3f);
            cursor.PlaceForCheck(rest, Vector2.zero);
            cursor.PinnedScreenPosition = rest;
        }
        catch (Exception ex) { Append("place comb exception: " + ex.Message); }
    }

    // 찍을 때의 달성도, 일그러짐 세기와 배경 재질 값, 솟는 지점 수, 배경 판(Ball Backdrop)을 한 줄씩 적는다.
    static void LookStage(string when)
    {
        try
        {
            HairyBallGoal[] goals = UnityEngine.Object.FindObjectsByType<HairyBallGoal>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (goals.Length == 0) Append(when + " goal: none");
            float achievement = 0f;
            foreach (HairyBallGoal g in goals)
            {
                achievement = g.Achievement;
                Append(when + " goal on " + g.gameObject.name + ": Achievement " + g.Achievement.ToString("0.000") + " NextRegion " + g.NextRegion + " RegionCount " + g.RegionCount + " Progress " + g.Progress.ToString("0.000") + " IsCleared " + g.IsCleared + " FarthestDegrees " + g.FarthestDegrees.ToString("0.0") + " TailShown " + g.TailShown.ToString("0.000"));
            }
            Append(when + " brushing so far: drags " + (current != null ? current.drags : 0) + " strokes " + (current != null ? current.strokes : 0));
            WarpLevel[] levels = UnityEngine.Object.FindObjectsByType<WarpLevel>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (levels.Length == 0) Append(when + " WarpLevel: none");
            foreach (WarpLevel l in levels)
                Append(when + " WarpLevel on " + l.gameObject.name + " enabled " + l.enabled + ": Level " + l.Level.ToString("0.000") + " Raw " + l.Raw.ToString("0.000") + " Touched " + l.Touched);
            PlayerHealth[] healths = UnityEngine.Object.FindObjectsByType<PlayerHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (healths.Length == 0) Append(when + " PlayerHealth: none");
            foreach (PlayerHealth h in healths)
                Append(when + " PlayerHealth on " + h.gameObject.name + " enabled " + h.enabled + " (the test holds its Update off): Health " + h.Health.ToString("0.00") + " Fraction " + h.Fraction.ToString("0.000") + " IsDead " + h.IsDead + " HasFailed " + h.HasFailed);
            SpikeExclaim[] marks = UnityEngine.Object.FindObjectsByType<SpikeExclaim>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (marks.Length == 0) Append(when + " SpikeExclaim: none");
            foreach (SpikeExclaim x in marks)
                Append(when + " SpikeExclaim on " + x.gameObject.name + ": VisibleMarks " + x.VisibleMarks + " ActiveMarks " + x.ActiveMarks + " AtRim " + x.AtRim + " Shown " + x.Shown);
            BallBackdropWarp[] warps = UnityEngine.Object.FindObjectsByType<BallBackdropWarp>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (warps.Length == 0) Append(when + " BallBackdropWarp: none");
            foreach (BallBackdropWarp w in warps)
            {
                MethodInfo wanted = typeof(BallBackdropWarp).GetMethod("WantedLevel", Any);
                object want = wanted != null ? wanted.Invoke(w, null) : null;
                Append(when + " BallBackdropWarp on " + w.gameObject.name + " active " + w.gameObject.activeInHierarchy + " enabled " + w.enabled
                    + ": Level " + w.Level.ToString("0.000") + " WantedLevel " + (want != null ? ((float)want).ToString("0.000") : "?")
                    + " LevelFor(Achievement) " + BackdropWarpLogic.LevelFor(achievement).ToString("0.000"));
            }
            ZeroFinder[] finders = UnityEngine.Object.FindObjectsByType<ZeroFinder>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (ZeroFinder z in finders)
                Append(when + " ZeroFinder: Spikes " + z.Spikes.Count + " Tufts " + z.Tufts.Count + " Zeros " + z.ZeroCount + " IndexSum " + z.IndexSum);
            BallBackdrop[] backs = UnityEngine.Object.FindObjectsByType<BallBackdrop>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (backs.Length == 0) Append(when + " Ball Backdrop: none");
            foreach (BallBackdrop b in backs)
            {
                var r = b.GetComponent<MeshRenderer>();
                Material m = null;
                PropertyInfo mp = typeof(BallBackdrop).GetProperty("Material", Any);
                if (mp != null) m = mp.GetValue(b, null) as Material;
                if (m == null && r != null) m = r.sharedMaterial;
                Shader s = m != null ? m.shader : null;
                Texture tex = m != null && m.HasProperty(BallBackdrop.TextureProperty) ? m.GetTexture(BallBackdrop.TextureProperty) : null;
                Append(when + " Ball Backdrop: object " + b.gameObject.name + " active " + b.gameObject.activeInHierarchy + " component enabled " + b.enabled + " renderer enabled " + (r != null && r.enabled)
                    + " position " + b.transform.position + " scale " + b.transform.lossyScale);
                Append(when + " Ball Backdrop material: " + (m != null ? m.name : "none") + " shader " + (s != null ? s.name : "none") + " isSupported " + (s != null && s.isSupported)
                    + " texture " + (tex != null ? tex.name + " " + tex.width + "x" + tex.height : "none"));
                if (m != null)
                    Append(when + " Ball Backdrop warp values: _WarpParams " + Vec(m, "_WarpParams") + " _WarpBall " + Vec(m, "_WarpBall") + " _WarpUvToCell " + Vec(m, "_WarpUvToCell"));
            }
            foreach (Camera cam in Camera.allCameras)
                Append(when + " camera " + cam.name + " clearFlags " + cam.clearFlags + " background " + cam.backgroundColor + " far " + cam.farClipPlane + " cullingMask " + cam.cullingMask);
            foreach (DirectionStrokeLayer d in UnityEngine.Object.FindObjectsByType<DirectionStrokeLayer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Append(when + " DirectionStrokeLayer: AverageMess " + d.AverageMess.ToString("0.000") + " strokes " + d.Count + " shader " + d.ShaderName);
            HudText(when);
        }
        catch (Exception e) { Append(when + " look stage exception: " + e.Message); }
    }

    // 재질에 그 값이 아직 한 번도 안 들어갔으면(세기 0이라 넘기지 않았다) 읽지 않고 그렇게 적는다.
    static string Vec(Material m, string name) => m.HasProperty(name) ? m.GetVector(name).ToString("0.000") : "(not set on the material)";

    static void HudText(string when)
    {
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (m == null || m.GetType().Name != "ZeroHud") continue;
            FieldInfo label = m.GetType().GetField("label", Any);
            var text = label != null ? label.GetValue(m) as Component : null;
            PropertyInfo p = text != null ? text.GetType().GetProperty("text") : null;
            Append(when + " ZeroHud label text: [" + (p != null ? p.GetValue(text, null) : "?") + "]");
        }
    }

    // 동그라미(SpikeRingLayer), 꼬리와 귀(BallCatParts), 느낌표, HUD 글(ZeroHud)을 형 이름으로 찾아 적는다. 게임 코드의 칸 이름에 기대지 않는다.
    static void LookAround()
    {
        try
        {
            MonoBehaviour[] all = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int rings = 0, cats = 0, huds = 0;
            foreach (MonoBehaviour m in all)
            {
                if (m == null) continue;
                string type = m.GetType().Name;
                string where = m.gameObject.name + " active " + m.gameObject.activeInHierarchy + " enabled " + m.enabled;
                if (type == "SpikeRingLayer") { rings++; Append("SpikeRingLayer on " + where + " children " + m.transform.childCount); }
                if (type == "BallCatParts") { cats++; Append("BallCatParts on " + where + " children " + Children(m.transform)); }
                if (type.IndexOf("Exclam", StringComparison.OrdinalIgnoreCase) >= 0 || type.IndexOf("Alert", StringComparison.OrdinalIgnoreCase) >= 0)
                    Append("exclamation type " + type + " on " + where + " children " + m.transform.childCount);
                if (type == "ZeroHud") huds++;
            }
            Append("found: SpikeRingLayer " + rings + " BallCatParts " + cats + " ZeroHud " + huds);
            foreach (Transform t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string n = t.name;
                if (n.IndexOf("Exclam", StringComparison.OrdinalIgnoreCase) >= 0 || n.Contains("느낌표") || n.IndexOf("Tail", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Ring", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Ear", StringComparison.OrdinalIgnoreCase) >= 0)
                    Append("object " + n + " active " + t.gameObject.activeInHierarchy + " parent " + (t.parent != null ? t.parent.name : "-"));
            }
        }
        catch (Exception e) { Append("look around exception: " + e.Message); }
    }

    static string Children(Transform t)
    {
        string s = "";
        foreach (Transform c in t) s += (s.Length > 0 ? "," : "") + c.name + (c.gameObject.activeInHierarchy ? "" : "(off)");
        return s.Length > 0 ? s : "-";
    }

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); }
        catch (Exception) { }
    }
}
