// 주문 280의 temp 확인. 임시 가지(ttailpull)에만 둔다. develop에 합치지 않는다.
// EditMode [UnityTest] 안에서 BallCatSandbox 를 열어 Play 에 들어가, 꼬리가 옆으로 보이게 공을 돌리고 봇이 빗어 정리를 끝낸 뒤
// TailPullLayer.Begin/Drag/End 로 꼬리를 끝까지 당긴다. 세 장(보임, 당김, 뽑힘)을 화면 최종 그림으로 찍는다.
// 방식은 origin/ttail 의 Assets/Editor/Tests/TailShotTests.cs (c166efb)를 따랐다.
// 부르는 줄: unity-test <worktree> EditMode TailPullShotTests TestName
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

public class TailPullShotTests
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "꼬리당기기";
    const string CatScenePath = "Assets/Scenes/BallCatSandbox.unity";
    const int DragCap = 700;
    const float DragHalfDegrees = 15f;
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    static string Report => Folder + Tag + "_동그라미숨김_look.txt";
    static string Shot(string name) => Folder + Tag + "_" + name + "_동그라미숨김.png";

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

    static IEnumerator NextFrame()
    {
        int frame = Time.frameCount;
        double from = EditorApplication.timeSinceStartup;
        do { yield return null; } while (Time.frameCount == frame && EditorApplication.timeSinceStartup - from < 2);
    }

    // 봇: 프레임마다 다음 구역을 꼬리 쪽으로 30도 끈다.
    static IEnumerator BrushUntilCleared(HairyBallBrush brush, HairyBallGoal goal)
    {
        float radius = BrushRadius(goal);
        Vector3 tail = goal.TailDirection;
        int drags = 0, logged = 0, lastRegion = -1, repeats = 0;
        brush.enabled = false;
        while (!goal.IsCleared && drags < DragCap)
        {
            if (!goal.TryGetNextRegion(out Vector3 center)) { Append("bot no next region"); break; }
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
            IEnumerator n = NextFrame();
            while (n.MoveNext()) yield return null;
            if (drags - logged >= 50)
            {
                logged = drags;
                Append("bot brushing: drags " + drags + " Achievement " + goal.Achievement.ToString("0.000") + " IsCleared " + goal.IsCleared);
            }
        }
        Append("bot brush end: drags " + drags + " Achievement " + goal.Achievement.ToString("0.000") + " IsCleared " + goal.IsCleared + (drags >= DragCap ? " (drag cap hit)" : ""));
        // 그래도 안 끝났으면 공 전체를 꼬리 반대편에서 꼬리 쪽으로 고리마다 쓸어 눕힌다(세 번까지).
        for (int pass = 0; pass < 3 && !goal.IsCleared; pass++)
        {
            for (float theta = 165f; theta >= 15f && !goal.IsCleared; theta -= 15f)
            {
                for (float phi = 0f; phi < 360f; phi += 20f)
                    Drag(brush, goal, radius, theta + DragHalfDegrees, theta - DragHalfDegrees, phi);
                IEnumerator n = NextFrame();
                while (n.MoveNext()) yield return null;
            }
            Append("sweep pass " + pass + ": Achievement " + goal.Achievement.ToString("0.000") + " IsCleared " + goal.IsCleared);
        }
        brush.enabled = true;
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

    static string Fx(Jam.Core.Effects.PixelFxPlayer fx)
    {
        if (fx == null) return "none";
        var r = fx.Renderer;
        return "playing " + fx.IsPlaying + " frame " + fx.Frame + " effect " + (fx.Effect != null ? fx.Effect.name : "none") + " renderer " + (r != null && r.enabled) + " sprite " + (r != null && r.sprite != null)
            + " position " + fx.transform.position + " scale " + fx.transform.localScale.x.ToString("0.000") + " bounds " + (r != null ? r.bounds.size.ToString() : "-") + " layer " + fx.gameObject.layer;
    }

    static IEnumerator Take(string name, HairyBallGoal goal, TailPullLayer layer)
    {
        Append(name + ": Achievement " + goal.Achievement.ToString("0.000") + " IsCleared " + goal.IsCleared + " FinishAsked " + goal.FinishAsked + " HoldFinish " + goal.HoldFinish
            + " | layer IsActive " + layer.IsActive + " IsGrabbing " + layer.IsGrabbing + " Pulled " + layer.Pulled.ToString("0.000") + " IsOut " + layer.IsOut + " IsHintShown " + layer.IsHintShown);
        Append(name + " hint: " + Fx(layer.Hint));
        Append(name + " burst: " + Fx(layer.Burst));
        BallCatParts parts = UnityEngine.Object.FindFirstObjectByType<BallCatParts>();
        if (parts != null) Append(name + " tail: TailScale " + parts.TailScale.ToString("0.000") + " TailStretch " + parts.TailStretch.ToString("0.000"));
        if (File.Exists(Shot(name))) File.Delete(Shot(name));
        ScreenCapture.CaptureScreenshot(Shot(name));
        for (int i = 0; i < 300 && !File.Exists(Shot(name)); i++) yield return null;
        Append("shot " + name + ": exists " + File.Exists(Shot(name)) + " frame " + Time.frameCount + " Screen " + Screen.width + "x" + Screen.height);
        for (int i = 0; i < 4; i++) yield return null;
    }

    // 효과가 한창인 프레임(가운데쯤)이 될 때까지 기다린다.
    static IEnumerator WaitFx(Func<Jam.Core.Effects.PixelFxPlayer> get, int frame, double cap)
    {
        double t = EditorApplication.timeSinceStartup;
        while (EditorApplication.timeSinceStartup - t < cap)
        {
            var fx = get();
            if (fx != null && fx.IsPlaying && fx.Frame >= frame && fx.Frame <= frame + 3) break;
            yield return null;
        }
    }

    [UnityTest]
    public IEnumerator TailPullShots()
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
        TailPullLayer layer = UnityEngine.Object.FindFirstObjectByType<TailPullLayer>();
        Append("cursor=" + (cursor != null) + " brush=" + (brush != null) + " goal=" + (goal != null) + " orbit=" + (orbit != null) + " layer=" + (layer != null));
        // 체력이 0이 되어 실패를 부르지 않게 체력 층을 끈다.
        foreach (PlayerHealth h in UnityEngine.Object.FindObjectsByType<PlayerHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None)) h.enabled = false;

        string result = "";
        FieldInfo spill = null;
        object spillBefore = null;
        object settings = goal != null ? goal.Settings : null;
        if (brush != null && goal != null && layer != null)
        {
            // 이 시험 안에서만 번짐을 끈다(봇이 정리를 끝낼 수 있게). 끝에 되돌린다.
            spill = settings != null ? settings.GetType().GetField("combSpill", Any) : null;
            if (spill != null && spill.FieldType == typeof(bool))
            {
                spillBefore = spill.GetValue(settings);
                spill.SetValue(settings, false);
            }
            Append("combSpill field " + (spill != null) + " before " + spillBefore);
            var hs = settings as HairyBallSettings;
            if (hs != null)
            {
                Append("settings: name " + hs.name + " path '" + AssetDatabase.GetAssetPath(hs) + "' tailPullEnabled " + hs.tailPullEnabled + " tailPullEffect " + hs.tailPullEffect + " hint " + (hs.tailPullHintEffect != null ? hs.tailPullHintEffect.name : "null") + " burst " + (hs.tailPullBurstEffect != null ? hs.tailPullBurstEffect.name : "null")
                    + " hintSize " + hs.tailPullHintSize + " burstSize " + hs.tailPullBurstSize + " dirty " + EditorUtility.IsDirty(hs));
                var fx = AssetDatabase.LoadAssetAtPath<Jam.Core.Effects.PixelFxAsset>("Assets/ScriptableObjects/Effects/TopDown/collect-burst.asset");
                if (fx != null && fx.GetFrame(0) != null) Append("collect-burst frame 0: rect " + fx.GetFrame(0).rect + " pivot " + fx.GetFrame(0).pivot + " bounds " + fx.GetFrame(0).bounds + " ppu " + fx.GetFrame(0).pixelsPerUnit + " LocalBounds " + fx.LocalBounds);
                Append("collect-burst loads " + (fx != null) + " guid " + AssetDatabase.AssetPathToGUID("Assets/ScriptableObjects/Effects/TopDown/collect-burst.asset") + " frames " + (fx != null ? fx.FrameCount : -1));
                string[] found = AssetDatabase.FindAssets("t:HairyBallSettings");
                foreach (string g in found) Append("settings asset: " + AssetDatabase.GUIDToAssetPath(g));
            }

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
            e = Wait(0.3, 6);
            while (e.MoveNext()) yield return null;

            // 정리 전: 당기기는 꺼져 있고 꼬리 자리에서 눌러도 잡히지 않는다.
            bool beforeGrab = layer.Begin(new Vector2(Screen.width * 0.75f, Screen.height * 0.45f));
            layer.End();
            Append("before clear: IsActive " + layer.IsActive + " Begin " + beforeGrab + " HoldFinish " + goal.HoldFinish);
            TMP_Text controls = null;
            foreach (TMP_Text text in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (text.name == TailPullLayer.ControlsLabelName) controls = text;
            Append("before clear controls: " + (controls != null ? controls.text : "(no label)"));

            e = BrushUntilCleared(brush, goal);
            while (e.MoveNext()) yield return null;
            result += goal.IsCleared ? "cleared " : "NOT cleared ";
            // 꼬리가 다 자라길 기다린다.
            e = Wait(3.5, 90);
            while (e.MoveNext()) yield return null;
            Append("after clear controls: " + (controls != null ? controls.text : "(no label)"));

            int outEvents = 0;
            layer.PulledOut += () => outEvents++;
            bool onScreen = layer.TryGetTailOnScreen(out Vector2 root, out Vector2 tip);
            Append("tail on screen " + onScreen + " root " + root + " tip " + tip + " camera " + Camera.main.pixelWidth + "x" + Camera.main.pixelHeight);

            e = WaitFx(() => layer.Hint, 4, 4);
            while (e.MoveNext()) yield return null;
            e = Take("보임", goal, layer);
            while (e.MoveNext()) yield return null;

            // 꼬리가 아닌 곳(공 한가운데)에서 누르면 잡히지 않는다.
            Vector2 ballScreen = Camera.main.WorldToScreenPoint(ball.position);
            bool offTail = layer.Begin(ballScreen);
            layer.End();
            Append("begin on ball centre " + ballScreen + ": " + offTail);

            // 꼬리 가운데를 잡고 꼬리 방향으로 끈다.
            layer.TryGetTailOnScreen(out root, out tip);
            Vector2 grab = Vector2.Lerp(root, tip, 0.6f);
            Vector2 direction = (tip - root).normalized;
            float full = (settings != null ? ((HairyBallSettings)settings).tailPullDistance : 0.25f) * Camera.main.pixelHeight;
            bool grabbed = layer.Begin(grab);
            Append("begin on tail " + grab + ": " + grabbed + " full distance " + full.ToString("0.0") + " direction " + direction);
            result += grabbed ? "grabbed " : "NOT grabbed ";
            // 직각으로 끌면 안 는다.
            layer.Drag(grab + new Vector2(-direction.y, direction.x) * full);
            Append("drag across: Pulled " + layer.Pulled.ToString("0.000"));
            bool early = false;
            for (int i = 1; i <= 6; i++)
            {
                early |= layer.Drag(grab + direction * full * 0.1f * i);
                IEnumerator n = NextFrame();
                while (n.MoveNext()) yield return null;
            }
            Append("drag 0.6: Pulled " + layer.Pulled.ToString("0.000") + " popped early " + early + " brush InputBlocked " + brush.InputBlocked);
            e = Wait(0.4, 10);
            while (e.MoveNext()) yield return null;
            e = WaitFx(() => layer.Hint, 4, 4);
            while (e.MoveNext()) yield return null;
            e = Take("당김", goal, layer);
            while (e.MoveNext()) yield return null;

            // 놓으면 되돌아간다. 다시 잡아 끝까지 당긴다.
            layer.End();
            e = Wait(0.6, 20);
            while (e.MoveNext()) yield return null;
            Append("released: Pulled " + layer.Pulled.ToString("0.000") + " IsOut " + layer.IsOut + " FinishAsked " + goal.FinishAsked);
            layer.TryGetTailOnScreen(out root, out tip);
            grab = Vector2.Lerp(root, tip, 0.6f);
            direction = (tip - root).normalized;
            grabbed = layer.Begin(grab);
            int pops = 0;
            for (int i = 1; i <= 12; i++)
            {
                if (layer.Drag(grab + direction * full * 0.1f * i)) pops++;
                if (i < 10)
                {
                    IEnumerator n = NextFrame();
                    while (n.MoveNext()) yield return null;
                }
            }
            layer.End();
            Append("pulled to the end: grabbed " + grabbed + " Drag returned true " + pops + " times, PulledOut events " + outEvents + " IsOut " + layer.IsOut + " FinishAsked " + goal.FinishAsked + " HoldFinish " + goal.HoldFinish);
            result += layer.IsOut && goal.FinishAsked && outEvents == 1 ? "pulled out, finish asked" : "NOT pulled out";
            e = WaitFx(() => layer.Burst, 4, 2);
            while (e.MoveNext()) yield return null;
            e = Take("뽑힘", goal, layer);
            while (e.MoveNext()) yield return null;
            e = Wait(1.5, 30);
            while (e.MoveNext()) yield return null;
            Append("1.5s later: IsOut " + layer.IsOut + " FinishAsked " + goal.FinishAsked + " Pulled " + layer.Pulled.ToString("0.000") + " hint " + Fx(layer.Hint));
        }
        else Append("missing brush, goal or layer");

        if (spill != null && spillBefore != null) spill.SetValue(settings, spillBefore);
        yield return new ExitPlayMode();
        Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying + " result: " + result);

        string missing = "";
        foreach (string name in new[] { "보임", "당김", "뽑힘" })
        {
            if (!File.Exists(Shot(name))) missing += " " + Shot(name);
            else Append(name + " file " + new FileInfo(Shot(name)).Length + " bytes");
        }
        if (missing.Length > 0) Assert.Fail("no picture:" + missing + " (log " + Report + ")");
        if (!result.Contains("pulled out, finish asked") || result.Contains("NOT")) Assert.Fail("bot: " + result + " (log " + Report + ")");
        Assert.Pass("bot: " + result + "; three pictures at " + Folder + Tag + "_*.png");
    }
}
