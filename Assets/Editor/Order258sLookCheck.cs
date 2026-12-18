// 주문 258의 temp 렌더 확인. 가지 t258s에만 둔다. develop에 합치지 않는다.
// HairyBallSandbox를 Play로 열고 2초 뒤 게임 카메라 그대로(픽셀 렌더러 포함) 960x540 한 장을 찍고,
// 공을 오른쪽 끌기처럼 60도 돌린 뒤 한 장 더 찍어 털과 영점 표시가 함께 도는지 본다.
using System;
using System.IO;
using BeforeJam.HairyBall;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class Order258sLookCheck
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Marker = Folder + "258s.marker";
    const string Report = Folder + "258s_look.txt";
    const string Picture = Folder + "258s_stage.png";
    const string Turned = Folder + "258s_turned.png";
    const string StateKey = "Order258s.State";

    static bool begun;
    static bool ticking;
    static double startAt = -1;
    static bool stopping;

    static Order258sLookCheck()
    {
        int state = SessionState.GetInt(StateKey, 0);
        if (state == 1 && EditorApplication.isPlayingOrWillChangePlaymode) { StartPlayWatch(); return; }
        if ((state == 1 || state == 2) && !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            SessionState.SetInt(StateKey, 3);
            Append("back in edit mode after reload: isPlaying=" + EditorApplication.isPlaying);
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
            EditorSceneManager.OpenScene(AssetDatabase.GUIDToAssetPath(guids[0]), OpenSceneMode.Single);
            Append("opened " + SceneManager.GetActiveScene().path);
        }
        catch (Exception e) { Append("open failed: " + e); return; }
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
        if (stopping || !EditorApplication.isPlaying) return;
        if (startAt < 0) { startAt = EditorApplication.timeSinceStartup; return; }
        if (EditorApplication.timeSinceStartup - startAt < 2.0) return;
        stopping = true;
        try { Look(); }
        catch (Exception e) { Append("look exception: " + e); }
        SessionState.SetInt(StateKey, 2);
        EditorApplication.isPlaying = false;
    }

    static void Look()
    {
        Camera cam = Camera.main;
        if (cam == null) { Append("no main camera"); return; }
        var finder = UnityEngine.Object.FindFirstObjectByType<ZeroFinder>();
        Transform ball = finder != null ? finder.transform : null;
        Append("camera pos " + V(cam.transform.position) + " euler " + V(cam.transform.eulerAngles) + " fov " + cam.fieldOfView + " clear " + cam.clearFlags + " bg " + cam.backgroundColor);
        Append("ambient " + RenderSettings.ambientMode + " " + RenderSettings.ambientSkyColor + " skybox " + (RenderSettings.skybox != null ? RenderSettings.skybox.name : "none"));
        foreach (var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            Append("light " + light.name + " " + light.type + " forward " + V(light.transform.forward) + " intensity " + light.intensity);
        var raster = UnityEngine.Object.FindFirstObjectByType<Core.RasterRendererSwitch>();
        Append("raster switch " + (raster != null ? raster.Current.ToString() : "missing"));
        if (ball != null)
        {
            float aspect = 16f / 9f;
            float half = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * aspect;
            float d = Vector3.Distance(cam.transform.position, ball.position);
            float body = Mathf.Tan(Mathf.Asin(1f / d)) / half;
            Append("ball distance " + d.ToString("0.000") + " body width share at 16:9 " + body.ToString("0.000"));
            Vector3 brushRay = cam.ScreenToViewportPoint(new Vector3(960f, 540f, 0f));
            Append("screen centre ray hits ball " + Physics.Raycast(cam.ScreenPointToRay(new Vector3(cam.pixelWidth * 0.5f, cam.pixelHeight * 0.5f, 0f)), 100f) + " pixel size " + cam.pixelWidth + "x" + cam.pixelHeight + " viewport of 960,540 " + V(brushRay));
            LogZeros(finder, "before turn");
        }
        Shoot(cam, Picture);
        if (ball != null)
        {
            ball.rotation = Quaternion.AngleAxis(-60f, Vector3.up) * ball.rotation;
            LogZeros(finder, "after 60 degree turn");
            foreach (Transform child in ball) Append("ball child " + child.name + " world " + V(child.position));
            Shoot(cam, Turned);
        }
    }

    static void LogZeros(ZeroFinder finder, string when)
    {
        var zeros = finder.Zeros;
        for (int i = 0; i < zeros.Count; i++)
            Append(when + " zero " + i + " local " + V(zeros[i].position) + " world " + V(finder.transform.TransformPoint(zeros[i].position)) + " index " + zeros[i].index);
    }

    static void Shoot(Camera cam, string path)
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
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.Destroy(tex);
        rt.Release();
        Append("render written " + path);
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
