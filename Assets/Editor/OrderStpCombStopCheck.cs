// 주문 271의 temp 확인. 가지 tcmb에만 둔다. develop에 합치지 않는다.
// HairyBallSandbox를 Play로 열고 빗이 가만히 있을 때, 오른쪽으로 끄는 중, 아래로 끄는 중 세 장을 화면 최종 그림으로 찍는다.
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
static class OrderStpCombStopCheck
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "stp4";
    const string StateKey = "Order" + Tag + "Comb.State";
    const int MoveFrames = 40;
    const int HoldFrames = 300;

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
    static int lastFrame = -1;
    static CombCursor cursor;
    static HairyBallBrush brush;
    static Vector2 center;
    static float diameter;
    static Vector2 at;

    static OrderStpCombStopCheck()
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
    }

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
                    // 픽셀화가 걸리게 15프레임과 2초를 기다린다.
                    if (now - startAt < 2 || Time.frameCount - startFrame < 15) return;
                    if (!Setup()) { Stop("missing cursor, brush or camera"); return; }
                    at = center + new Vector2(0f, diameter * 0.25f);
                    cursor.PlaceForCheck(at, Vector2.zero);
                    Next(1);
                    return;
                case 1:
                    if (frames < 4) return;
                    Next(2);
                    return;
                case 2:
                    // 찍힌 뒤 오른쪽으로 끈다. PinnedScreenPosition만 옮겨 CombCursor의 LateUpdate가 실제로 각도를 돌리게 한다.
                    if (frames < 4) return;
                    DragThenStop(new Vector2(center.x - 200f, center.y + diameter * 0.25f), new Vector2(3f, 0f), "right", 4);
                    return;
                case 3:
                    if (frames < 3) return;
                    Capture("right");
                    Next(4);
                    return;
                case 4:
                    if (frames < 4) return;
                    DragThenStop(new Vector2(center.x + 200f, center.y - 100f), new Vector2(-2.2f, 2.2f), "upleft", 6);
                    return;
                case 5:
                    if (frames < 3) return;
                    Capture("down");
                    Next(6);
                    return;
                case 6:
                    if (frames < 30) return;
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

    // phase에 든 뒤 4프레임째부터 MoveFrames 동안 step씩 옮기고, 그 뒤 각도가 target에 닿을 때까지(많아야 HoldFrames) 멈춰 기다린다.
    static void Drag(Vector2 from, Vector2 step, float target, string name, int nextPhase)
    {
        int i = frames - 4;
        if (i <= MoveFrames)
        {
            at = from + step * i;
            cursor.PinnedScreenPosition = at;
            if (i % 5 == 0) Append(name + " move " + i + " at " + V(at) + " angle " + cursor.AngleDegrees.ToString("0.0"));
            return;
        }
        bool reached = Mathf.Abs(Mathf.DeltaAngle(cursor.AngleDegrees, target)) < 0.5f;
        if (!reached && i < MoveFrames + HoldFrames) return;
        Append(name + " drag end: reached=" + reached + " frames " + i + " angle " + cursor.AngleDegrees.ToString("0.0") + " step " + V(step));
        if (name == "right") TrySweat();
        Next(nextPhase);
    }

    const int StopMoveFrames = 5;
    static float stoppedAt;

    // phase에 든 뒤 4프레임째부터 StopMoveFrames 동안 step씩 옮기고 멈춘다. 멈춘 뒤 1초와 90프레임이 지날 때까지 프레임마다 각도를 적는다.
    static void DragThenStop(Vector2 from, Vector2 step, string name, int nextPhase)
    {
        int i = frames - 4;
        if (i <= StopMoveFrames)
        {
            at = from + step * i;
            cursor.PinnedScreenPosition = at;
            Append(name + " move " + i + " dt=" + Time.unscaledDeltaTime.ToString("0.0000") + " at " + V(at) + " angle=" + cursor.AngleDegrees.ToString("0.00"));
            if (i == StopMoveFrames) stoppedAt = Time.unscaledTime;
            return;
        }
        int n = i - StopMoveFrames;
        float t = Time.unscaledTime - stoppedAt;
        // n이 1인 틱은 마지막 이동이 LateUpdate에서 반영된 바로 뒤다: 마우스가 멈춘 프레임의 각도.
        if (n == 1) Append(name + " stop frame angle=" + cursor.AngleDegrees.ToString("0.00") + " screen=" + Screen.width + "x" + Screen.height + " degreesPerPixel=" + CombAngle.DegreesPerPixelFor(Screen.height).ToString("0.00"));
        Append(name + " stopped frame " + n + " t=" + t.ToString("0.000") + " angle=" + cursor.AngleDegrees.ToString("0.00"));
        if ((n >= 90 && t >= 1f) || n >= 3000)
        {
            Append(name + " hold end: frames " + n + " t=" + t.ToString("0.000") + " angle=" + cursor.AngleDegrees.ToString("0.00"));
            Next(nextPhase);
        }
    }

    static bool Setup()
    {
        cursor = UnityEngine.Object.FindFirstObjectByType<CombCursor>();
        brush = cursor != null ? cursor.Brush : null;
        Camera cam = brush != null ? CombCursor.ViewCamera(brush) : null;
        Append("cursor=" + (cursor != null) + " brush=" + (brush != null) + " camera=" + (cam != null) + " Screen " + Screen.width + "x" + Screen.height);
        if (cursor == null || brush == null || cam == null) return false;
        Vector3 c = cam.WorldToScreenPoint(CombCursor.BallCenter(brush));
        center = new Vector2(c.x, c.y);
        diameter = CombCursor.BallScreenDiameter(brush);
        Append("camera pixels " + cam.pixelWidth + "x" + cam.pixelHeight + " ball center " + V(center) + " ball diameter " + diameter.ToString("0.0"));
        return true;
    }

    static void Capture(string name)
    {
        RectTransform r = cursor.CombRect;
        Append("shot " + name + ": AngleDegrees " + cursor.AngleDegrees.ToString("0.0") + " asked at " + V(at) + " comb anchored " + V(r.anchoredPosition)
            + " localEuler z " + r.localEulerAngles.z.ToString("0.0") + " size " + V(r.sizeDelta) + " PixelScale " + cursor.PixelScale
            + " width/ball " + (r.sizeDelta.x / Mathf.Max(diameter, 1f)).ToString("0.00") + " face " + cursor.Face + " frame " + Time.frameCount);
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

    // 땀방울이 빗과 함께 돌지 않는지 보려고 오른쪽 그림 직전에 띄워 본다. 시그니처를 모르니 리플렉션으로 부른다.
    static void TrySweat()
    {
        try
        {
            Type t = typeof(CombCursor).Assembly.GetType("BeforeJam.HairyBall.Comb.CombReactions");
            if (t == null) { Append("no CombReactions type"); return; }
            MethodInfo m = t.GetMethod("ShowSweat", BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static);
            if (m == null) { Append("no ShowSweat"); return; }
            ParameterInfo[] ps = m.GetParameters();
            var args = new object[ps.Length];
            string sig = "";
            for (int i = 0; i < ps.Length; i++)
            {
                Type pt = ps[i].ParameterType;
                sig += (i > 0 ? ", " : "") + pt.Name + " " + ps[i].Name;
                if (ps[i].HasDefaultValue) args[i] = ps[i].DefaultValue;
                else if (pt == typeof(Vector2)) args[i] = at;
                else if (pt == typeof(Vector3)) args[i] = new Vector3(at.x, at.y, 0f);
                else if (pt == typeof(float)) args[i] = 0.8f;
                else args[i] = pt.IsValueType ? Activator.CreateInstance(pt) : null;
            }
            object target = m.IsStatic ? null : UnityEngine.Object.FindFirstObjectByType(t);
            Append("ShowSweat(" + sig + ") static=" + m.IsStatic + " target=" + (target != null));
            if (!m.IsStatic && target == null) return;
            m.Invoke(target, args);
        }
        catch (Exception e)
        {
            Append("sweat failed: " + e.Message);
        }
    }

    static string V(Vector2 v) => "(" + v.x.ToString("0.0") + ", " + v.y.ToString("0.0") + ")";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); }
        catch (Exception) { }
    }
}
