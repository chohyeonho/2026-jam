// 주문 262의 temp 실행 확인. 가지 t262a에만 둔다. develop에 합치지 않는다.
// HairyBallSandbox를 Play로 열고, 털이 뾰족하게 솟는 지점 하나를 앞에 두고 한 장, 그 지점을 20도쯤 끈 뒤 한 장을 찍는다.
// 장마다 지점 자리와 동그라미 자리(월드와 화면)를 적어 동그라미가 따라가는지 숫자로 보인다.
using System;
using System.IO;
using BeforeJam.HairyBall;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class Order262aPlayCheck
{
    const string Marker = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\262a.marker";
    const string Report = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\262a_play.txt";
    const string FrontPicture = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\262a_front.png";
    const string DraggedPicture = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\262a_dragged.png";
    const string SettingsPath = "Assets/ScriptableObjects/HairyBall/HairyBallSettings.asset";
    const string StateKey = "Order262a.State";
    const float StepDegrees = 2f;
    const int Steps = 10;
    const double LimitSeconds = 60;

    static bool begun;
    static bool ticking;
    static double startAt = -1;
    static bool started;
    static bool stopping;
    static int lastFrame = -1;
    static int step;
    static int settle;
    static HairyBallBrush brush;
    static ZeroFinder finder;
    static HairyBallGoal goal;
    static SpikeRingLayer layer;
    static HairyBallSettings settings;
    static Vector3 tail;
    static Vector3 firstZero;
    static Vector3 cameraPosition;
    static Quaternion cameraRotation;

    static Order262aPlayCheck()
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
            if (now - startAt > LimitSeconds) { Stop("timeout"); return; }
            if (!started)
            {
                if (now - startAt < 2) return;
                started = true;
                Setup();
                if (brush == null || finder == null || layer == null) { Stop("missing brush, finder or ring layer"); return; }
                Shot("front", FrontPicture);
                bool grabbed = brush.BeginStroke(firstZero);
                Append("BeginStroke at " + V(firstZero) + " grabbed=" + grabbed + " IsGrabbing=" + brush.IsGrabbing);
                lastFrame = Time.frameCount;
                return;
            }
            if (Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            if (step < Steps)
            {
                Vector3 from = brush.GrabbedZero.normalized;
                Vector3 to = Vector3.RotateTowards(from, tail, StepDegrees * Mathf.Deg2Rad, 0f).normalized;
                brush.Stroke(from, to);
                step++;
                Append("step " + step + " grabbed " + V(brush.GrabbedZero) + " moved from start " + Vector3.Angle(brush.GrabbedZero, firstZero).ToString("0.0") + " deg, IsGrabbing=" + brush.IsGrabbing);
                return;
            }
            settle++;
            if (settle < 3) return; // 영점 찾기가 LateUpdate에서 다시 세게 둔다
            Shot("dragged", DraggedPicture);
            Stop("done");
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
        layer = UnityEngine.Object.FindFirstObjectByType<SpikeRingLayer>();
        settings = AssetDatabase.LoadAssetAtPath<HairyBallSettings>(SettingsPath);
        int layers = UnityEngine.Object.FindObjectsByType<SpikeRingLayer>(FindObjectsSortMode.None).Length;
        Append("brush=" + (brush != null) + " finder=" + (finder != null) + " goal=" + (goal != null) + " ringLayer=" + (layer != null) + " ringLayers=" + layers + " settings=" + (settings != null));
        if (finder == null || layer == null) return;
        tail = HairyBallGoal.TailOf(settings).normalized;
        Append("ring shader=" + layer.ShaderName + " renderQueue=" + SpikeRingLayer.RenderQueue + " quadSize(r=1)=" + SpikeRingLogic.QuadSize(1f).ToString("0.0000") + " diameterPerBall=" + SpikeRingLogic.DiameterPerBall + " lift=" + SpikeRingLogic.Lift);
        var zeros = finder.Zeros;
        Append("zeros " + zeros.Count + ", index sum " + finder.IndexSum);
        float best = -1f;
        for (int i = 0; i < zeros.Count; i++)
        {
            float angle = Vector3.Angle(zeros[i].position, tail);
            Append("  zero " + i + " at " + V(zeros[i].position) + " index " + zeros[i].index + " angle to tail " + angle.ToString("0.0"));
            if (zeros[i].index == 0 || angle <= best) continue;
            best = angle;
            firstZero = zeros[i].position.normalized;
        }
        // 꼬리에서 가장 먼 지점을 앞에 둔다. 카메라는 두 장 모두 같은 자리에 둔다.
        Transform ball = finder.transform;
        Vector3 dir = ball.TransformDirection(firstZero).normalized;
        float radius = ball.lossyScale.x;
        cameraPosition = ball.position + dir * (radius * 4f) + Vector3.up * (radius * 0.6f);
        cameraRotation = Quaternion.LookRotation(ball.position - cameraPosition, Vector3.up);
        Append("ball center " + V(ball.position) + " radius " + radius.ToString("0.000") + " camera at " + V(cameraPosition));
    }

    static void Shot(string name, string picture)
    {
        Camera cam = Camera.main;
        if (cam == null) { Append(name + ": render skipped, no camera"); return; }
        cam.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
        var rt = new RenderTexture(960, 540, 24);
        var old = cam.targetTexture;
        cam.targetTexture = rt;
        layer.Refresh(cam);

        Transform ball = finder.transform;
        float radius = ball.lossyScale.x;
        var zeros = finder.Zeros;
        var rings = layer.Rings;
        Append(name + ": cleared=" + (goal != null && goal.IsCleared) + " IsGrabbing=" + brush.IsGrabbing + " zeros " + zeros.Count + " rings " + rings.Count);
        Vector3 c = cam.WorldToScreenPoint(ball.position);
        Vector3 edge = cam.WorldToScreenPoint(ball.position + cam.transform.right * radius);
        float ballPixels = 2f * Vector2.Distance(c, edge);
        Append(name + ": ball screen center " + S(c) + " ball diameter " + ballPixels.ToString("0.0") + " px");
        for (int i = 0; i < zeros.Count; i++)
        {
            if (zeros[i].index == 0) continue;
            Vector3 n = ball.TransformDirection(zeros[i].position.normalized).normalized;
            Vector3 surface = ball.position + n * radius;
            Vector3 tip = ball.position + n * (radius * (1f + SpikeRingLogic.Lift));
            string line = name + ": point " + i + " index " + zeros[i].index + " local " + V(zeros[i].position) + " world " + V(surface) + " screen " + S(cam.WorldToScreenPoint(surface))
                + " moved from first " + Vector3.Angle(zeros[i].position, firstZero).ToString("0.0") + " deg";
            bool found = false;
            for (int k = 0; k < rings.Count; k++)
            {
                if (rings[k].zero != i) continue;
                found = true;
                Vector3 ringScreen = cam.WorldToScreenPoint(rings[k].world);
                Vector3 right = cam.WorldToScreenPoint(rings[k].world + cam.transform.right * (SpikeRingLogic.QuadSize(radius) * 0.5f * rings[k].scale * SpikeRingLogic.RingPixels / SpikeRingLogic.TextureSize));
                float ringPixels = 2f * Vector2.Distance(ringScreen, right);
                line += " | ring world " + V(rings[k].world) + " screen " + S(ringScreen) + " scale " + rings[k].scale.ToString("0.00")
                    + " ring-to-point-tip world " + Vector3.Distance(rings[k].world, tip).ToString("0.00000")
                    + " ring-to-point screen " + Vector2.Distance(ringScreen, cam.WorldToScreenPoint(surface)).ToString("0.0") + " px"
                    + " ring diameter " + ringPixels.ToString("0.0") + " px = " + (ringPixels / ballPixels).ToString("0.000") + " of ball";
            }
            if (!found) line += " | no ring (back side or cleared)";
            Append(line);
        }

        cam.Render();
        var previous = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
        tex.Apply();
        RenderTexture.active = previous;
        cam.targetTexture = old;
        File.WriteAllBytes(picture, tex.EncodeToPNG());
        UnityEngine.Object.Destroy(tex);
        rt.Release();
        Append(name + ": render written " + picture);
    }

    static void Stop(string why)
    {
        stopping = true;
        Append("stop: " + why);
        try
        {
            if (brush != null) brush.EndStroke();
        }
        catch (Exception e)
        {
            Append("stop exception: " + e);
        }
        SessionState.SetInt(StateKey, 2);
        EditorApplication.isPlaying = false;
    }

    static void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            Append("log " + type + ": " + condition + " | " + (stackTrace ?? string.Empty).Split('\n')[0]);
    }

    static string V(Vector3 v) => "(" + v.x.ToString("0.000") + ", " + v.y.ToString("0.000") + ", " + v.z.ToString("0.000") + ")";

    static string S(Vector3 v) => "(" + v.x.ToString("0.0") + ", " + v.y.ToString("0.0") + ")";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + Environment.NewLine); }
        catch { }
    }
}
