// 주문 279의 temp 확인. 임시 가지(tshot1)에만 둔다. develop에 합치지 않는다.
// EditMode [UnityTest] 안에서 HairyBallSandbox 를 열어 Play 에 들어가, 방향 획을 빗기 전(before), 오른쪽 절반만 빗은 뒤(half),
// 모두 빗은 뒤(done) 세 장을 화면 최종 그림(HUD 와 빗까지)으로 찍고 나온다. unity-test 호출이 도는 동안 Play 가 돌아 다른 호출이 끊지 못한다.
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

public class OrderShotTests
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "되돌림A_47dad00";
    const float CloseDistance = 2.9f;
    const string ScenePath = "Assets/Scenes/HairyBallSandbox.unity";
    const int Passes = 6;
    const int PassFrames = 30;

    static string Report => Folder + Tag + "_look.txt";
    static string Shot(string name) => Folder + Tag + "_" + name + ".png";

    [UnityTest]
    public IEnumerator StrokeShots()
    {
        LogAssert.ignoreFailingMessages = true;
        // 도메인이 다시 실린 뒤 틀이 이 앞부분을 다시 돌려도 Play 안에서는 장면을 다시 열지 않는다.
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Append("begin " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Append("opened " + SceneManager.GetActiveScene().path);
        }
        yield return new EnterPlayMode();
        Append("in play: isPlaying=" + EditorApplication.isPlaying + " active scene " + SceneManager.GetActiveScene().name);

        // 픽셀화가 걸리게 15프레임과 1초를 기다린다.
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

            // 빗은 공 밖 오른쪽 위에 세워 둔다. 획을 가리지 않는다.
            Vector2 rest = center + new Vector2(diameter * 0.62f, diameter * 0.3f);
            cursor.PlaceForCheck(rest, Vector2.zero);
            for (int i = 0; i < 4; i++) yield return null;

            Append("before: " + mess());
            LookStage("before");
            ScreenCapture.CaptureScreenshot(Shot("before"));
            for (int i = 0; i < 300 && !File.Exists(Shot("before")); i++) yield return null;
            Append("shot before: exists " + File.Exists(Shot("before")) + " frame " + Time.frameCount);
            for (int i = 0; i < 4; i++) yield return null;

            // 공의 오른쪽 절반을 세로 줄 Passes개로, 줄마다 PassFrames 프레임에 걸쳐 위아래로 번갈아 빗는다.
            // 숨은 편집기에는 마우스가 없어 HairyBallBrush.Update 를 끄고 공개 Stroke 를 직접 부르며, 비공개 dragging, lastLocal 을 리플렉션으로 채운다.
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
                if (i % PassFrames == 0) hasPrevious = false; // 줄을 바꿀 때는 잇지 않는다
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
                // 게임 프레임이 하나 넘어갈 때까지 기다린다.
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
            LookStage("half");
            ScreenCapture.CaptureScreenshot(Shot("half"));
            for (int i = 0; i < 300 && !File.Exists(Shot("half")); i++) yield return null;
            Append("shot half: exists " + File.Exists(Shot("half")) + " frame " + Time.frameCount);
            for (int i = 0; i < 4; i++) yield return null;

            // 반쯤 빗은 그대로 가까이 당긴다: OrbitCamera 의 비공개 distance 를 줄여 공이 화면 세로를 거의 채우게 한다. 빗은 화면 구석에 둔다.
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
            LookStage("close");
            LookAround();
            ScreenCapture.CaptureScreenshot(Shot("close"));
            for (int i = 0; i < 300 && !File.Exists(Shot("close")); i++) yield return null;
            Append("shot close: exists " + File.Exists(Shot("close")) + " frame " + Time.frameCount);
            for (int i = 0; i < 10; i++) yield return null;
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

    // 주문 289의 CatShots 는 576590e 기준 그림에서는 돌리지 않는다: 시험 표시를 떼어 부르지 않는 코드로만 남긴다.
    const string CatScenePath = "Assets/Scenes/BallCatSandbox.unity";
    IEnumerator CatShotsNotRun()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Append("cat begin " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            EditorSceneManager.OpenScene(CatScenePath, OpenSceneMode.Single);
            Append("cat opened " + SceneManager.GetActiveScene().path);
        }
        yield return new EnterPlayMode();
        Append("cat in play: isPlaying=" + EditorApplication.isPlaying + " active scene " + SceneManager.GetActiveScene().name);
        double t0 = EditorApplication.timeSinceStartup;
        int f0 = Time.frameCount;
        while (EditorApplication.timeSinceStartup - t0 < 1 || Time.frameCount - f0 < 15)
        {
            if (EditorApplication.timeSinceStartup - t0 > 60) { Append("cat frames do not advance: " + (Time.frameCount - f0)); break; }
            yield return null;
        }
        Append("cat waited " + (EditorApplication.timeSinceStartup - t0).ToString("0.00") + "s frames " + (Time.frameCount - f0) + " Screen " + Screen.width + "x" + Screen.height);
        // 빗은 공 밖 오른쪽 위에 세워 둔다.
        CombCursor cursor = UnityEngine.Object.FindFirstObjectByType<CombCursor>();
        if (cursor != null) cursor.PlaceForCheck(new Vector2(Screen.width * 0.88f, Screen.height * 0.82f), Vector2.zero);
        for (int i = 0; i < 4; i++) yield return null;
        LookStage("cat");
        LookAround();
        ScreenCapture.CaptureScreenshot(Shot("cat"));
        for (int i = 0; i < 300 && !File.Exists(Shot("cat")); i++) yield return null;
        Append("shot cat: exists " + File.Exists(Shot("cat")) + " frame " + Time.frameCount);
        for (int i = 0; i < 10; i++) yield return null;
        yield return new ExitPlayMode();
        Append("cat back in edit mode: isPlaying=" + EditorApplication.isPlaying);
        if (!File.Exists(Shot("cat"))) Assert.Fail("no picture: " + Shot("cat") + " (log " + Report + ")");
        Append("cat file " + new FileInfo(Shot("cat")).Length + " bytes");
        Assert.Pass("cat picture at " + Shot("cat"));
    }

    // 찍을 때의 달성도와 배경 판(Ball Backdrop)의 있음, 켜짐, 재질 셰이더, 셰이더 지원을 한 줄씩 적는다.
    static void LookStage(string when)
    {
        try
        {
            HairyBallGoal[] goals = UnityEngine.Object.FindObjectsByType<HairyBallGoal>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (goals.Length == 0) Append(when + " goal: none");
            foreach (HairyBallGoal g in goals)
                Append(when + " goal on " + g.gameObject.name + ": Progress " + g.Progress.ToString("0.000") + " IsCleared " + g.IsCleared + " FarthestDegrees " + g.FarthestDegrees.ToString("0.0"));
            // 576590e 에는 방 그림 배경(BallBackdrop)이 없어 그 부분은 뺐다.
            foreach (Camera cam in Camera.allCameras)
                Append(when + " camera " + cam.name + " clearFlags " + cam.clearFlags + " background " + cam.backgroundColor + " far " + cam.farClipPlane + " cullingMask " + cam.cullingMask);
        }
        catch (Exception e) { Append(when + " look stage exception: " + e.Message); }
    }

    // 동그라미(SpikeRingLayer), 꼬리(BallCatParts), 느낌표, HUD 글(ZeroHud)을 형 이름으로 찾아 적는다. 게임 코드의 칸 이름에 기대지 않는다.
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
                if (type == "ZeroHud")
                {
                    huds++;
                    Append("ZeroHud on " + where);
                    FieldInfo label = m.GetType().GetField("label", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                    var text = label != null ? label.GetValue(m) as Component : null;
                    if (text == null) Append("ZeroHud label: none");
                    else
                    {
                        PropertyInfo p = text.GetType().GetProperty("text");
                        var rect = text.transform as RectTransform;
                        Append("ZeroHud label text: [" + (p != null ? p.GetValue(text, null) : "?") + "] active " + text.gameObject.activeInHierarchy
                            + (rect != null ? " position " + rect.position + " anchorMin " + rect.anchorMin + " anchorMax " + rect.anchorMax : ""));
                    }
                }
            }
            Append("found: SpikeRingLayer " + rings + " BallCatParts " + cats + " ZeroHud " + huds);
            foreach (Transform t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string n = t.name;
                if (n.IndexOf("Exclam", StringComparison.OrdinalIgnoreCase) >= 0 || n.Contains("느낌표") || n.IndexOf("Tail", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Ring", StringComparison.OrdinalIgnoreCase) >= 0)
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

    static string V(Vector2 v) => "(" + v.x.ToString("0.0") + ", " + v.y.ToString("0.0") + ")";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); }
        catch (Exception) { }
    }
}
