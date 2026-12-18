// 주문 279의 temp 확인. 가지 tstk2에만 둔다. develop에 합치지 않는다.
// HairyBallSandbox를 Play로 열고 방향 획을 빗기 전, 오른쪽 절반만 빗은 뒤, 모두 빗은 뒤 세 장을 화면 최종 그림으로 찍는다.
using System;
using System.IO;
using System.Reflection;
using BeforeJam.HairyBall;
using BeforeJam.HairyBall.Comb;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class OrderStkStrokeCheck
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "stk2";
    const string StateKey = "Order" + Tag + "Stroke.State";
    const int Passes = 6;
    const int PassFrames = 30;

    static string Marker => Folder + Tag + ".marker";
    static string Report => Folder + Tag + "_look.txt";
    static string Shot(string name) => Folder + Tag + "_" + name + ".png";

    static bool begun;
    static bool ticking;
    static bool stopping;
    static double startAt = -1;
    static int startFrame = -1;
    static int phase;
    static int frames;
    static double phaseAt;
    static int lastFrame = -1;
    static CombCursor cursor;
    static HairyBallBrush brush;
    static DirectionStrokeLayer layer;
    static Camera cam;
    static Transform fieldTransform;
    static FieldInfo draggingField;
    static FieldInfo lastLocalField;
    static Vector2 center;
    static float diameter;
    static Vector2 at;
    static bool hasPrevious;
    static Vector3 previous;
    static int hits;
    static int misses;

    static OrderStkStrokeCheck()
    {
        int state = SessionState.GetInt(StateKey, 0);
        if (state == 1 && EditorApplication.isPlayingOrWillChangePlaymode)
        {
            StartPlayWatch();
            return;
        }
        if (state >= 1 && state < 3 && !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            SessionState.SetInt(StateKey, 3);
            Append("reload in edit mode while state " + state + ": isPlaying=" + EditorApplication.isPlaying);
            return;
        }
        if (state >= 3) return;
        EditorApplication.update += FirstTick;
    }

    // 다른 확인의 Play가 돌고 있으면 그것이 끝날 때까지 틱마다 기다린다.
    static void FirstTick()
    {
        if (begun || File.Exists(Marker)) { EditorApplication.update -= FirstTick; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        EditorApplication.update -= FirstTick;
        Begin();
    }

    static void Begin()
    {
        if (begun) return;
        if (File.Exists(Marker)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        begun = true;
        File.WriteAllText(Marker, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        Append("begin " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        try
        {
            string[] guids = AssetDatabase.FindAssets("HairyBallSandbox t:Scene");
            if (guids.Length == 0) { Append("no HairyBallSandbox scene found"); return; }
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            Append("opened " + SceneManager.GetActiveScene().path);
        }
        catch (Exception e)
        {
            Append("open failed: " + e);
            return;
        }
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        SessionState.SetInt(StateKey, 1);
        EditorApplication.isPlaying = true;
    }

    static void StartPlayWatch()
    {
        if (ticking) return;
        ticking = true;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        EditorApplication.update += PlayTick;
    }

    static void OnPlayModeChanged(PlayModeStateChange change)
    {
        Append("play mode: " + change);
        if (change == PlayModeStateChange.EnteredPlayMode && SessionState.GetInt(StateKey, 0) == 1) StartPlayWatch();
        if (change == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetInt(StateKey, 3);
            EditorApplication.update -= PlayTick;
            Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
        }
    }

    static void Stop(string why)
    {
        if (stopping) return;
        stopping = true;
        Append("stop: " + why);
        SessionState.SetInt(StateKey, 2);
        EditorApplication.isPlaying = false;
    }

    static void Next(int to)
    {
        phase = to;
        frames = 0;
        phaseAt = EditorApplication.timeSinceStartup;
    }

    static string Mess() => layer != null ? "AverageMess " + layer.AverageMess.ToString("0.000") + " strokes " + layer.Count + " shader " + layer.ShaderName : "no stroke layer";

    static void PlayTick()
    {
        if (!EditorApplication.isPlaying || stopping) return;
        double now = EditorApplication.timeSinceStartup;
        if (startAt < 0)
        {
            startAt = now;
            startFrame = Time.frameCount;
            Append("in play, active scene " + SceneManager.GetActiveScene().name);
        }
        if (Time.frameCount == lastFrame) return;
        lastFrame = Time.frameCount;
        frames++;
        try
        {
            switch (phase)
            {
                case 0:
                    // 픽셀화가 걸리게 15프레임과 1초를 기다린다.
                    if (now - startAt < 1 || Time.frameCount - startFrame < 15) return;
                    if (!Setup()) { Stop("missing cursor, brush or camera"); return; }
                    // 빗은 공 밖 오른쪽 위에 세워 둔다. 획을 가리지 않는다.
                    at = center + new Vector2(diameter * 0.62f, diameter * 0.3f);
                    cursor.PlaceForCheck(at, Vector2.zero);
                    Next(1);
                    return;
                case 1:
                    if (frames < 4) return;
                    Append("before: " + Mess());
                    Capture("before");
                    Next(2);
                    return;
                case 2:
                    if (frames < 4) return;
                    CombRightHalf();
                    return;
                case 3:
                    if (now - phaseAt < 0.5 || frames < 4) return;
                    Append("half: " + Mess() + " hits " + hits + " misses " + misses);
                    Capture("half");
                    Next(4);
                    return;
                case 4:
                    if (frames < 4) return;
                    if (layer != null) layer.CombAllForCheck();
                    Append("CombAllForCheck called: " + (layer != null));
                    Next(5);
                    return;
                case 5:
                    if (now - phaseAt < 0.5 || frames < 4) return;
                    Append("done: " + Mess());
                    Capture("done");
                    Next(6);
                    return;
                case 6:
                    if (frames < 30) return;
                    Shrink("before");
                    Shrink("half");
                    Shrink("done");
                    Stop("done");
                    return;
            }
        }
        catch (Exception e)
        {
            Append("tick exception: " + e);
            Stop("exception");
        }
    }

    // 공의 오른쪽 절반을 세로 줄 Passes개로, 줄마다 PassFrames 프레임에 걸쳐 위아래로 번갈아 빗는다.
    // 숨은 편집기에는 마우스가 없어 HairyBallBrush.Update가 끌기를 읽지 못한다. 그래서 그 Update를 끄고 공개 Stroke를 직접 부르며,
    // 방향 획 겹이 읽는 IsCombing과 CombPoint(비공개 dragging, lastLocal)를 리플렉션으로 채운다. 빗 그림은 PinnedScreenPosition으로 같이 옮긴다.
    static void CombRightHalf()
    {
        int i = frames - 4;
        int total = Passes * PassFrames;
        if (i == 0)
        {
            brush.enabled = false;
            hasPrevious = false;
        }
        if (i >= total)
        {
            if (draggingField != null) draggingField.SetValue(brush, false);
            brush.EndStroke();
            brush.enabled = true;
            at = center + new Vector2(diameter * 0.62f, diameter * 0.3f);
            cursor.PinnedScreenPosition = at;
            Append("half comb end: frames " + i + " hits " + hits + " misses " + misses + " " + Mess());
            Next(3);
            return;
        }
        int pass = i / PassFrames;
        float u = (i % PassFrames) / (float)(PassFrames - 1);
        float x = Mathf.Lerp(0.06f, 0.44f, pass / (float)(Passes - 1));
        float half = Mathf.Sqrt(Mathf.Max(0f, 0.25f - x * x)) * 0.85f;
        float y = Mathf.Lerp(half, -half, pass % 2 == 0 ? u : 1f - u);
        at = center + new Vector2(x * diameter, y * diameter);
        cursor.PinnedScreenPosition = at;
        if (i % PassFrames == 0) hasPrevious = false; // 줄을 바꿀 때는 잇지 않는다
        Ray ray = cam.ScreenPointToRay(new Vector3(at.x, at.y, 0f));
        if (!Physics.Raycast(ray, out RaycastHit hit, 100f)) { misses++; return; }
        Vector3 p = fieldTransform.InverseTransformPoint(hit.point);
        if (p.sqrMagnitude < 1e-12f) { misses++; return; }
        Vector3 local = p.normalized;
        hits++;
        if (hasPrevious) brush.Stroke(previous, local);
        previous = local;
        hasPrevious = true;
        if (lastLocalField != null) lastLocalField.SetValue(brush, local);
        if (draggingField != null) draggingField.SetValue(brush, true);
        if (i % 15 == 0) Append("half move " + i + " pass " + pass + " at " + V(at) + " hit " + hit.collider.name + " IsCombing " + brush.IsCombing + " " + Mess());
    }

    static bool Setup()
    {
        cursor = UnityEngine.Object.FindFirstObjectByType<CombCursor>();
        brush = cursor != null ? cursor.Brush : null;
        cam = brush != null ? CombCursor.ViewCamera(brush) : null;
        layer = UnityEngine.Object.FindFirstObjectByType<DirectionStrokeLayer>();
        Append("cursor=" + (cursor != null) + " brush=" + (brush != null) + " camera=" + (cam != null) + " layer=" + (layer != null) + " Screen " + Screen.width + "x" + Screen.height);
        if (layer == null) Append("no stroke layer");
        if (cursor == null || brush == null || cam == null) return false;
        BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        draggingField = typeof(HairyBallBrush).GetField("dragging", flags);
        lastLocalField = typeof(HairyBallBrush).GetField("lastLocal", flags);
        FieldInfo f = typeof(HairyBallBrush).GetField("field", flags);
        var sphere = f != null ? f.GetValue(brush) as Component : null;
        fieldTransform = layer != null && layer.Field != null ? layer.Field.transform : (sphere != null ? sphere.transform : brush.transform);
        Append("dragging field=" + (draggingField != null) + " lastLocal field=" + (lastLocalField != null) + " field transform " + fieldTransform.name);
        Vector3 c = cam.WorldToScreenPoint(CombCursor.BallCenter(brush));
        center = new Vector2(c.x, c.y);
        diameter = CombCursor.BallScreenDiameter(brush);
        Append("camera pixels " + cam.pixelWidth + "x" + cam.pixelHeight + " ball center " + V(center) + " ball diameter " + diameter.ToString("0.0")
            + " diameter/screen height " + (diameter / Mathf.Max(Screen.height, 1)).ToString("0.000"));
        return true;
    }

    static void Capture(string name)
    {
        Append("shot " + name + ": comb at " + V(at) + " frame " + Time.frameCount);
        ScreenCapture.CaptureScreenshot(Shot(name));
    }

    // 1920x1080처럼 넓으면 절반으로 줄여 다시 저장한다.
    static void Shrink(string name)
    {
        string path = Shot(name);
        if (!File.Exists(path)) { Append("no file " + path); return; }
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(File.ReadAllBytes(path));
        int w = tex.width, h = tex.height;
        if (w <= 1000) { Append(name + " saved " + w + "x" + h); UnityEngine.Object.DestroyImmediate(tex); return; }
        int hw = w / 2, hh = h / 2;
        Color32[] src = tex.GetPixels32();
        var dst = new Color32[hw * hh];
        for (int y = 0; y < hh; y++)
            for (int x = 0; x < hw; x++)
            {
                Color32 a = src[(y * 2) * w + x * 2], b = src[(y * 2) * w + x * 2 + 1], c = src[(y * 2 + 1) * w + x * 2], d = src[(y * 2 + 1) * w + x * 2 + 1];
                dst[y * hw + x] = new Color32((byte)((a.r + b.r + c.r + d.r) / 4), (byte)((a.g + b.g + c.g + d.g) / 4), (byte)((a.b + b.b + c.b + d.b) / 4), 255);
            }
        var small = new Texture2D(hw, hh, TextureFormat.RGBA32, false);
        small.SetPixels32(dst);
        small.Apply();
        File.WriteAllBytes(path, small.EncodeToPNG());
        Append(name + " saved " + w + "x" + h + " shrunk to " + hw + "x" + hh);
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(small);
    }

    static string V(Vector2 v) => "(" + v.x.ToString("0.0") + ", " + v.y.ToString("0.0") + ")";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); }
        catch (Exception) { }
    }
}
