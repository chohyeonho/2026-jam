// 주문 261의 temp 실행 확인. 가지 tarw2에만 둔다. develop에 합치지 않는다.
// HairyBallSandbox를 Play로 열고 화살표 겹을 세 번 찍는다: 빗기 전, 화면 오른쪽 반을 꼬리 쪽으로 빗은 뒤, 장을 꼬리 쪽 방향으로 채운 뒤.
using System;
using System.IO;
using BeforeJam.HairyBall;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class Orderarw2PlayCheck
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Marker = Folder + "arw2.marker";
    const string Report = Folder + "arw2_play.txt";
    const string BeforePicture = Folder + "arw2_before.png";
    const string HalfPicture = Folder + "arw2_half.png";
    const string DonePicture = Folder + "arw2_done.png";
    const string StateKey = "Orderarw2.State";
    const int Passes = 12;
    const float StrokeRadians = 0.2f;

    static bool begun;
    static bool ticking;
    static double startAt = -1;
    static double phaseAt = -1;
    static bool started;
    static bool stopping;
    static int lastFrame = -1;
    static int phase;
    static int pass;
    static HairyBallBrush brush;
    static HairyBallGoal goal;
    static SphereField field;
    static ArrowGuideLayer layer;
    static Vector3 tail;

    static Orderarw2PlayCheck()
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
        if (File.Exists(Marker)) return;
        Append("loaded: state " + state + " playing " + EditorApplication.isPlayingOrWillChangePlaymode);
        EditorApplication.delayCall += Begin;
        EditorApplication.update += FirstTick;
    }

    // 다른 확인 스크립트가 먼저 Play를 켰으면 편집 모드로 돌아올 때까지 틱마다 다시 본다.
    static void FirstTick()
    {
        if (begun) { EditorApplication.update -= FirstTick; return; }
        Begin();
    }

    static void Begin()
    {
        if (begun) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        begun = true;
        EditorApplication.update -= FirstTick;
        if (File.Exists(Marker)) return;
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
            if (now - startAt > 90) { Stop("timeout in phase " + phase); return; }
            if (!started)
            {
                if (now - startAt < 2) return;
                started = true;
                Setup();
                if (brush == null || field == null || layer == null) { Stop("missing brush, field or arrow layer"); return; }
                phase = 0;
                phaseAt = now;
                lastFrame = Time.frameCount;
                return;
            }
            if (Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            switch (phase)
            {
                case 0:
                    if (now - phaseAt < 1.0) return;
                    Shot(BeforePicture, "before");
                    phase = 1;
                    pass = 0;
                    break;
                case 1:
                    int strokes = CombPass();
                    pass++;
                    Append("comb pass " + pass + ": " + strokes + " strokes, shown " + layer.ShownCount);
                    if (pass >= Passes)
                    {
                        brush.EndStroke();
                        phase = 2;
                        phaseAt = now;
                    }
                    break;
                case 2:
                    if (now - phaseAt < 1.0) return;
                    Shot(HalfPicture, "half");
                    FillTailward();
                    phase = 3;
                    phaseAt = now;
                    break;
                case 3:
                    if (now - phaseAt < 1.0) return;
                    Shot(DonePicture, "done");
                    Stop("done");
                    break;
            }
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
        goal = UnityEngine.Object.FindFirstObjectByType<HairyBallGoal>();
        field = UnityEngine.Object.FindFirstObjectByType<SphereField>();
        layer = UnityEngine.Object.FindFirstObjectByType<ArrowGuideLayer>();
        int layers = UnityEngine.Object.FindObjectsByType<ArrowGuideLayer>(FindObjectsSortMode.None).Length;
        Append("brush=" + (brush != null) + " goal=" + (goal != null) + " field=" + (field != null) + " arrow layers=" + layers);
        if (field == null || layer == null) return;
        tail = HairyBallGoal.TailOf(field.Settings).normalized;
        var renderer = layer.GetComponent<MeshRenderer>();
        Material material = renderer != null ? renderer.sharedMaterial : null;
        Append("tail=" + V(tail) + " points=" + layer.Points.Length + " size=" + ArrowGuideLayer.ArrowSize + " lift=" + ArrowGuideLayer.Lift
            + " show=" + ArrowGuideLogic.ShowAngleDegrees + " hide=" + ArrowGuideLogic.HideAngleDegrees
            + " shader=" + (material != null && material.shader != null ? material.shader.name : "none")
            + " texture=" + (material != null && material.mainTexture != null ? material.mainTexture.width + "x" + material.mainTexture.height + " " + material.mainTexture.filterMode : "none"));
        Camera cam = Camera.main;
        if (cam != null) Append("camera at " + V(cam.transform.position) + " fov " + cam.fieldOfView + " ball at " + V(field.transform.position) + " scale " + field.transform.lossyScale.x);
        if (brush != null) brush.EndStroke();
    }

    static bool Facing(Vector3 local, out float side)
    {
        side = 0f;
        Camera cam = Camera.main;
        if (cam == null) return false;
        Transform ball = field.transform;
        Vector3 dir = ball.TransformDirection(local).normalized;
        Vector3 world = ball.position + dir * ball.lossyScale.x;
        side = Vector3.Dot(dir, cam.transform.right);
        return Vector3.Dot(dir, (cam.transform.position - world).normalized) > 0f;
    }

    // 카메라에서 보이는 반구의 화면 오른쪽 반에 있는 자리마다 꼬리 쪽으로 한 번씩 빗는다.
    static int CombPass()
    {
        int strokes = 0;
        Vector3[] points = layer.Points;
        for (int i = 0; i < points.Length; i++)
        {
            if (!Facing(points[i], out float side) || side <= 0.05f) continue;
            if (!ArrowGuideLogic.TryTailward(points[i], tail, out Vector3 _)) continue;
            Vector3 to = Vector3.RotateTowards(points[i], tail, StrokeRadians, 0f).normalized;
            brush.Stroke(points[i], to);
            strokes++;
        }
        return strokes;
    }

    // 테스트용으로 정점 벡터를 모두 꼬리 쪽 방향(꼬리 방향을 접평면에 내린 것)으로 채운다.
    static void FillTailward()
    {
        int count = field.Vertices.Count;
        for (int i = 0; i < count; i++) field.SetVector(i, Vector3.ProjectOnPlane(tail, field.Vertices[i]));
        field.NotifyChanged();
        Append("filled " + count + " vertex vectors with the tailward direction");
    }

    static void Shot(string picture, string label)
    {
        int shown = layer.ShownCount, front = 0, frontRight = 0, frontLeft = 0;
        float mean = field.MeanLength();
        int over = 0, between = 0, under = 0, undefined = 0;
        Vector3[] points = layer.Points;
        for (int i = 0; i < points.Length; i++)
        {
            float angle = ArrowGuideLogic.AngleFromTailward(points[i], field.Evaluate(points[i]), mean, tail);
            if (angle < 0f) undefined++;
            else if (angle > ArrowGuideLogic.ShowAngleDegrees) over++;
            else if (angle < ArrowGuideLogic.HideAngleDegrees) under++;
            else between++;
            if (!layer.IsShown(i) || !Facing(points[i], out float side)) continue;
            front++;
            if (side > 0f) frontRight++; else frontLeft++;
        }
        Append(label + ": arrows shown " + shown + " of " + points.Length + ", facing camera " + front + " (screen left " + frontLeft + ", screen right " + frontRight + ")"
            + "; angle over show " + over + ", between " + between + ", under hide " + under + ", undefined " + undefined
            + "; cleared " + (goal != null && goal.IsCleared));
        Camera cam = Camera.main;
        if (cam == null) { Append(label + ": render skipped, no camera"); return; }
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
        File.WriteAllBytes(picture, tex.EncodeToPNG());
        UnityEngine.Object.Destroy(tex);
        rt.Release();
        Append(label + ": render written " + picture);
    }

    static void Stop(string why)
    {
        stopping = true;
        Append("stop: " + why);
        SessionState.SetInt(StateKey, 2);
        EditorApplication.isPlaying = false;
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
