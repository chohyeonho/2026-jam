// 주문 258의 temp 렌더 확인(px1). 가지 tpx에만 둔다. develop에 합치지 않는다.
// HairyBallSandbox를 Play로 열고 10프레임 뒤 픽셀화 상태를 적고 씬의 게임 카메라로 960x540에 찍는다.
using System;
using System.IO;
using Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class Px1LookCheck
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "pal1";
    const string StateKey = "Px1LookCheck.State";
    const int WaitFrames = 10;

    static string Marker => Folder + Tag + ".marker";
    static string Report => Folder + Tag + "_look.txt";

    static bool begun;
    static bool ticking;
    static bool stopping;
    static int startFrame = -1;

    static Px1LookCheck()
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
            State("edit mode before play");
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

    static void Stop(string why)
    {
        if (stopping) return;
        stopping = true;
        Append("stop: " + why);
        SessionState.SetInt(StateKey, 2);
        EditorApplication.isPlaying = false;
    }

    static void PlayTick()
    {
        if (!EditorApplication.isPlaying || stopping) return;
        try
        {
            if (startFrame < 0)
            {
                startFrame = Time.frameCount;
                Append("in play, active scene " + SceneManager.GetActiveScene().name + " frame " + startFrame);
                State("first play tick");
                return;
            }
            if (Time.frameCount - startFrame < WaitFrames) return;
            State("after " + (Time.frameCount - startFrame) + " frames");
            Camera cam = Camera.main;
            if (cam == null) { Stop("missing camera"); return; }
            Append("camera pixel " + cam.pixelWidth + "x" + cam.pixelHeight + " targetTexture=" + (cam.targetTexture != null));
            Shot(cam);
            RequestShot(cam);
            State("after shots");
            Stop("done");
        }
        catch (Exception e)
        {
            Append("tick exception: " + e);
            Stop("exception");
        }
    }

    static void State(string when)
    {
        var loaded = RasterCellsRendererFeature.Loaded;
        Append(when + ": Loaded.Count=" + loaded.Count);
        for (int i = 0; i < loaded.Count; i++)
        {
            RasterCellsRendererFeature f = loaded[i];
            Append("  feature " + i + " " + (f != null ? f.name + " Mode=" + f.Mode + " isActive=" + f.isActive : "null"));
        }
        foreach (RasterRendererSwitch s in UnityEngine.Object.FindObjectsByType<RasterRendererSwitch>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Append("  switch on " + s.gameObject.name + " Current=" + s.Current + " enabled=" + s.isActiveAndEnabled + " UseCellsFeature=" + s.UseCellsFeature);
    }

    // 고치기 전 그림(scn1_before.png)과 같은 방식: 카메라의 targetTexture에 그린다.
    static void Shot(Camera cam)
    {
        var rt = new RenderTexture(960, 540, 24);
        var old = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        Save(rt, Folder + Tag + "_pixel.png");
        cam.targetTexture = old;
        rt.Release();
    }

    // 렌더 파이프라인의 렌더 요청으로 찍는다(scn1_pixel.png의 방식).
    static void RequestShot(Camera cam)
    {
        try
        {
            var rt = new RenderTexture(960, 540, 24);
            var request = new RenderPipeline.StandardRequest();
            request.destination = rt;
            bool supported = RenderPipeline.SupportsRenderRequest(cam, request);
            Append("request shot: StandardRequest supported=" + supported);
            if (supported)
            {
                RenderPipeline.SubmitRenderRequest(cam, request);
                Save(rt, Folder + Tag + "_request.png");
            }
            rt.Release();
        }
        catch (Exception e)
        {
            Append("request shot exception: " + e);
        }
    }

    static void Save(RenderTexture rt, string picture)
    {
        var previous = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
        tex.Apply();
        RenderTexture.active = previous;
        File.WriteAllBytes(picture, tex.EncodeToPNG());
        UnityEngine.Object.Destroy(tex);
        Append("render written " + picture);
    }

    static void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert || type == LogType.Warning)
            Append("log " + type + ": " + condition + " | " + (stackTrace ?? "").Split('\n')[0]);
    }

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + Environment.NewLine); }
        catch { }
    }
}
