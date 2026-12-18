// 주문 255의 temp 렌더 확인. 가지 t255s에만 둔다. develop에 합치지 않는다.
// HairyBallSandbox를 Play로 열고 2초 뒤, 털이 뾰족하게 솟는 지점 하나를 정면(화면 가운데)과 옆(공의 윤곽)에서 한 장씩 찍는다.
using System;
using System.IO;
using BeforeJam.HairyBall;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class Order255sLookCheck
{
    const string Tag = "255s";
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    // 둘째 돌림: 첫 돌림(255s.marker)은 Play에 든 뒤 2초 전에 Play가 밖에서 끝나 렌더가 없었다.
    const string Run = "255t";
    const string Marker = Folder + Run + ".marker";
    const string Report = Folder + Tag + "_look.txt";
    const string Front = Folder + Tag + "_spike_front.png";
    const string Side = Folder + Tag + "_spike_side.png";
    const string SettingsPath = "Assets/ScriptableObjects/HairyBall/HairyBallSettings.asset";
    const string StateKey = "Order" + Run + ".State";

    static bool begun;
    static bool ticking;
    static double startAt = -1;
    static bool stopping;

    static Order255sLookCheck()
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
        if (now - startAt < 2) return;
        try
        {
            Look();
        }
        catch (Exception e)
        {
            Append("look exception: " + e);
        }
        Stop("rendered");
    }

    static void Look()
    {
        var finder = UnityEngine.Object.FindFirstObjectByType<ZeroFinder>();
        var hair = UnityEngine.Object.FindFirstObjectByType<HairRenderer>();
        var settings = AssetDatabase.LoadAssetAtPath<HairyBallSettings>(SettingsPath);
        Append("finder=" + (finder != null) + " hair=" + (hair != null) + " settings=" + (settings != null));
        if (settings != null)
            Append("settings: hairCount=" + settings.hairCount + " hairWidth=" + settings.hairWidth + " swirlRadiusDegrees=" + settings.swirlRadiusDegrees
                + " swirlWidthScale=" + settings.swirlWidthScale + " swirlHeightScale=" + settings.swirlHeightScale + " spikeConverge=" + settings.spikeConverge
                + " spikeGatherDegrees=" + settings.spikeGatherDegrees + " spikeLengthScale=" + settings.spikeLengthScale
                + " (asset has spikeGatherDegrees line: " + AssetHas("spikeGatherDegrees") + ", spikeLengthScale line: " + AssetHas("spikeLengthScale") + ")");
        if (hair != null && hair.Mesh != null) Append("hair mesh vertices " + hair.Mesh.vertexCount);
        if (finder == null) return;
        var zeros = finder.Zeros;
        Append("zeros " + zeros.Count + ", index sum " + finder.IndexSum);
        Vector3 local = Vector3.zero;
        for (int i = 0; i < zeros.Count; i++)
        {
            Append("  zero " + i + " at " + V(zeros[i].position) + " index " + zeros[i].index);
            if (local == Vector3.zero && zeros[i].index != 0) local = zeros[i].position.normalized;
        }
        if (local == Vector3.zero) { Append("no zero with nonzero index"); return; }
        Camera cam = Camera.main;
        if (cam == null) { Append("render skipped: no camera"); return; }
        Transform ball = finder.transform;
        Vector3 center = ball.position;
        Vector3 dir = ball.TransformDirection(local).normalized;
        float radius = ball.lossyScale.x;
        Vector3 point = center + dir * radius;
        Vector3 up = Mathf.Abs(Vector3.Dot(dir, Vector3.up)) < 0.9f ? Vector3.up : Vector3.forward;

        // 정면: 그 지점의 바깥쪽 축 위에서 지점을 내려다본다. 지점이 화면 가운데다.
        cam.transform.position = center + dir * (radius * 3f);
        cam.transform.LookAt(point, up);
        Shoot(cam, Front);
        Append("front written " + Front + " looking at zero " + V(local));

        // 옆: 지점에서 축에 수직인 쪽으로 물러나 지점을 본다. 시선이 지점에서 공에 접하니 지점이 공의 윤곽에 온다. 축이 화면 위쪽이다.
        Vector3 perp = Vector3.Cross(dir, up).normalized;
        cam.transform.position = point + perp * (radius * 2.5f);
        cam.transform.LookAt(point, dir);
        Shoot(cam, Side);
        Append("side written " + Side + " zero on the silhouette, its axis up");
    }

    static string AssetHas(string field)
    {
        try { return File.ReadAllText(SettingsPath).Contains(field + ":").ToString(); }
        catch (Exception e) { return "read failed " + e.Message; }
    }

    static void Shoot(Camera cam, string file)
    {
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
        File.WriteAllBytes(file, tex.EncodeToPNG());
        UnityEngine.Object.Destroy(tex);
        rt.Release();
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
