// 주문 255의 temp 실행 확인(둘째 판). 가지 t255c에만 둔다. develop에 합치지 않는다.
// HairyBallSandbox를 Play로 열고, 꼬리에서 가장 먼 털이 뾰족하게 솟는 지점을 잡아 꼬리 쪽으로 2도씩 끌며 진척을 적는다.
// 255a 확인(Order255aPlayCheck.cs)을 바탕으로 표지, 로그, 렌더 이름을 바꾸고, 걸음은 10걸음마다 한 줄, 시간 제한은 60초다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BeforeJam.HairyBall;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class Order255cPlayCheck
{
    const string Marker = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\255c.marker";
    const string Report = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\255c_play.txt";
    const string Picture = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\255c_spike.png";
    const string SettingsPath = "Assets/ScriptableObjects/HairyBall/HairyBallSettings.asset";
    const string StateKey = "Order255c.State";
    const float StepDegrees = 2f;
    const double DragSeconds = 60;
    const int LogEvery = 10;

    static bool begun;
    static bool ticking;
    static double startAt = -1;
    static double dragAt = -1;
    static bool started;
    static bool stopping;
    static int lastFrame = -1;
    static int step;
    static HairyBallBrush brush;
    static ZeroFinder finder;
    static HairyBallGoal goal;
    static HairyBallSettings settings;
    static Vector3 tail;
    static Vector3 firstZero;

    static Order255cPlayCheck()
    {
        int state = SessionState.GetInt(StateKey, 0);
        if (state == 1 && EditorApplication.isPlayingOrWillChangePlaymode)
        {
            StartPlayWatch();
            return;
        }
        if (state == 2 && !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            SessionState.SetInt(StateKey, 3);
            Append("back in edit mode after reload: isPlaying=" + EditorApplication.isPlaying);
            return;
        }
        if (state == 1 && !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            SessionState.SetInt(StateKey, 3);
            Append("reload in edit mode while state 1: isPlaying=" + EditorApplication.isPlaying);
            return;
        }
        EditorApplication.delayCall += Begin;
        EditorApplication.update += FirstTick;
    }

    static void FirstTick()
    {
        EditorApplication.update -= FirstTick;
        Begin();
    }

    static void Begin()
    {
        if (begun) return;
        begun = true;
        if (File.Exists(Marker)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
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
        Application.logMessageReceived += OnLog;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        SessionState.SetInt(StateKey, 1);
        EditorApplication.isPlaying = true;
    }

    static void StartPlayWatch()
    {
        if (ticking) return;
        ticking = true;
        Application.logMessageReceived += OnLog;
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
            Application.logMessageReceived -= OnLog;
            Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
        }
    }

    static void PlayTick()
    {
        if (!EditorApplication.isPlaying || stopping) return;
        double now = EditorApplication.timeSinceStartup;
        if (startAt < 0)
        {
            startAt = now;
            Append("in play, active scene " + SceneManager.GetActiveScene().name);
        }
        try
        {
            if (!started)
            {
                if (now - startAt < 2) return;
                started = true;
                Setup();
                if (brush == null || finder == null) { Stop("missing brush or finder"); return; }
                dragAt = now;
                lastFrame = Time.frameCount;
                return;
            }
            if (Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            if (goal != null && goal.IsCleared)
            {
                Append("Cleared at " + DateTime.Now.ToString("HH:mm:ss.fff") + " after " + (now - dragAt).ToString("0.0") + "s, step " + step
                    + ", PuzzleFlow.IsRunning=" + PuzzleFlowRunning() + ", " + Describe());
                Stop("cleared");
                return;
            }
            if (now - dragAt > DragSeconds)
            {
                Append("no Cleared within " + DragSeconds + "s at step " + step + ": " + Describe());
                Stop("timeout");
                return;
            }
            DragStep();
        }
        catch (Exception e)
        {
            Append("tick exception: " + e);
            Stop("exception");
        }
    }

    static void Setup()
    {
        brush = UnityEngine.Object.FindFirstObjectByType<HairyBallBrush>();
        finder = UnityEngine.Object.FindFirstObjectByType<ZeroFinder>();
        goal = UnityEngine.Object.FindFirstObjectByType<HairyBallGoal>();
        settings = AssetDatabase.LoadAssetAtPath<HairyBallSettings>(SettingsPath);
        Append("brush=" + (brush != null) + " finder=" + (finder != null) + " goal=" + (goal != null) + " settings=" + (settings != null));
        if (settings == null) return;
        tail = HairyBallGoal.TailOf(settings).normalized;
        Append("tailDirection=" + V(tail) + " goalRadius=" + settings.goalRadiusDegrees + " grabRadius=" + settings.grabRadius
            + " grabStrength=" + settings.grabStrength + " grabCoreFraction=" + settings.grabCoreFraction + " goalHoldFactor=" + settings.goalHoldFactor
            + " brushRadius=" + settings.brushRadius);
        if (finder == null) return;
        var zeros = finder.Zeros;
        Append("zeros " + zeros.Count + ", index sum " + finder.IndexSum);
        for (int i = 0; i < zeros.Count; i++)
            Append("  zero " + i + " at " + V(zeros[i].position) + " index " + zeros[i].index + " angle to tail " + Vector3.Angle(zeros[i].position, tail).ToString("0.0"));
        if (goal != null) Append("goal progress " + goal.Progress.ToString("0.000") + " farthest " + goal.FarthestDegrees.ToString("0.0") + " cleared " + goal.IsCleared);
        if (brush != null && Farthest(out Vector3 far))
        {
            firstZero = far;
            bool grabbed = brush.BeginStroke(far);
            Append("BeginStroke at farthest " + V(far) + " angle " + Vector3.Angle(far, tail).ToString("0.0") + " grabbed=" + grabbed);
        }
    }

    // 꼬리에서 가장 먼 지수가 0이 아닌 영점(목표 판정의 D가 가리키는 것).
    static bool Farthest(out Vector3 position)
    {
        position = Vector3.zero;
        float best = -1f;
        var zeros = finder.Zeros;
        for (int i = 0; i < zeros.Count; i++)
        {
            if (zeros[i].index == 0) continue;
            float angle = Vector3.Angle(zeros[i].position, tail);
            if (angle <= best) continue;
            best = angle;
            position = zeros[i].position.normalized;
        }
        return best >= 0f;
    }

    static void DragStep()
    {
        // 잡은 지점이 목표 반경 절반 안에 들면 놓고, 다음으로 먼 지점을 잡는다.
        if (!brush.IsGrabbing || Vector3.Angle(brush.GrabbedZero, tail) < settings.goalRadiusDegrees * 0.5f)
        {
            brush.EndStroke();
            if (Farthest(out Vector3 far) && Vector3.Angle(far, tail) > settings.goalRadiusDegrees * 0.5f)
            {
                bool grabbed = brush.BeginStroke(far);
                Append("step " + step + ": regrab farthest " + V(far) + " angle " + Vector3.Angle(far, tail).ToString("0.0") + " grabbed=" + grabbed);
                if (!grabbed) return;
            }
            else return;
        }
        Vector3 from = brush.GrabbedZero.normalized;
        Vector3 to = Vector3.RotateTowards(from, tail, StepDegrees * Mathf.Deg2Rad, 0f).normalized;
        brush.Stroke(from, to);
        step++;
        if (step % LogEvery == 0) Append("step " + step + " " + Describe());
    }

    static string Describe()
    {
        Vector3 g = brush.GrabbedZero;
        float nearest = 999f;
        int count = 0;
        var zeros = finder.Zeros;
        for (int i = 0; i < zeros.Count; i++)
        {
            if (zeros[i].index == 0) continue;
            count++;
            nearest = Mathf.Min(nearest, Vector3.Angle(zeros[i].position, g));
        }
        string text = "grabbed " + V(g) + " toTail " + Vector3.Angle(g, tail).ToString("0.0") + " nearestZeroToGrab " + nearest.ToString("0.0")
            + " nonzero " + count + "/" + zeros.Count + " sum " + finder.IndexSum;
        if (goal != null) text += " D " + goal.FarthestDegrees.ToString("0.0") + " progress " + goal.Progress.ToString("0.000");
        return text;
    }

    static void Stop(string why)
    {
        stopping = true;
        Append("stop: " + why);
        try
        {
            if (brush != null) brush.EndStroke();
            if (finder != null)
            {
                var zeros = finder.Zeros;
                for (int i = 0; i < zeros.Count; i++)
                    Append("  final zero " + i + " at " + V(zeros[i].position) + " index " + zeros[i].index + " angle to tail " + Vector3.Angle(zeros[i].position, tail).ToString("0.0"));
            }
            RenderSpike();
        }
        catch (Exception e)
        {
            Append("stop exception: " + e);
        }
        SessionState.SetInt(StateKey, 2);
        EditorApplication.isPlaying = false;
    }

    // 처음 잡은 털이 뾰족하게 솟는 지점이 지금 있는 자리(영점 하나)를 화면 가운데에 두고 한 장 찍는다.
    static void RenderSpike()
    {
        Camera cam = Camera.main;
        if (cam == null || finder == null) { Append("render skipped: no camera"); return; }
        Vector3 local = firstZero;
        float best = 999f;
        var zeros = finder.Zeros;
        for (int i = 0; i < zeros.Count; i++)
        {
            if (zeros[i].index == 0) continue;
            float a = Vector3.Angle(zeros[i].position, brush != null ? brush.GrabbedZero : firstZero);
            if (a < best) { best = a; local = zeros[i].position.normalized; }
        }
        Transform ball = finder.transform;
        Vector3 center = ball.position;
        Vector3 dir = ball.TransformDirection(local).normalized;
        float radius = ball.lossyScale.x;
        cam.transform.position = center + dir * (radius * 4f) + Vector3.up * (radius * 0.6f);
        cam.transform.LookAt(center + dir * radius, Vector3.up);
        var rt = new RenderTexture(960, 540, 24);
        var old = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        var previous = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
        tex.Apply();
        RenderTexture.active = previous;
        cam.targetTexture = old;
        File.WriteAllBytes(Picture, tex.EncodeToPNG());
        UnityEngine.Object.Destroy(tex);
        rt.Release();
        Append("render written " + Picture + " looking at zero " + V(local) + " angle to tail " + Vector3.Angle(local, tail).ToString("0.0"));
    }

    static string PuzzleFlowRunning()
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type;
            try { type = Array.Find(assembly.GetTypes(), t => t.Name == "PuzzleFlow"); }
            catch { continue; }
            if (type == null) continue;
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
            PropertyInfo p = type.GetProperty("IsRunning", flags);
            if (p != null) return Convert.ToString(p.GetValue(null));
            FieldInfo f = type.GetField("IsRunning", flags);
            if (f != null) return Convert.ToString(f.GetValue(null));
            return "no IsRunning on " + type.FullName;
        }
        return "no PuzzleFlow type";
    }

    static void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            Append("log " + type + ": " + condition + " | " + (stackTrace ?? "").Split('\n')[0]);
    }

    static string V(Vector3 v) => "(" + v.x.ToString("0.000") + ", " + v.y.ToString("0.000") + ", " + v.z.ToString("0.000") + ")";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + Environment.NewLine); }
        catch { }
    }
}
