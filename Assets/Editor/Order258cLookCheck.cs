// 주문 258의 temp 렌더 확인. 가지 t258c에만 둔다. develop에 합치지 않는다.
// HairyBallSandbox를 Play로 열고, 빗을 공 가운데에 두어 보통 얼굴, 땀방울 반응, 반짝이 반응을 960x540으로 찍는다.
// 화면 위 캔버스도 나오게, 찍는 동안 빗 캔버스를 카메라 캔버스로 바꾸고 카메라를 960x540 렌더 텍스처에 그린다.
using System;
using System.IO;
using BeforeJam.HairyBall;
using BeforeJam.HairyBall.Comb;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class Order258cLookCheck
{
    const string Dir = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "258c";
    const string StateKey = "Order258c.State";
    static string Marker => Dir + Tag + ".marker";
    static string Report => Dir + Tag + "_look.txt";

    static bool begun;
    static bool ticking;
    static bool stopping;
    static float startAt = -1f;
    static float stageAt;
    static int stageFrame;
    static int stage;
    static Camera cam;
    static RenderTexture rt;
    static CombCursor comb;
    static CombReactions reactions;
    static HairyBallBrush brush;

    static Order258cLookCheck()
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

    static bool Waited(float seconds) => Time.unscaledTime - stageAt >= seconds && Time.frameCount - stageFrame >= 3;

    static void Next()
    {
        stage++;
        stageAt = Time.unscaledTime;
        stageFrame = Time.frameCount;
    }

    static void PlayTick()
    {
        if (!EditorApplication.isPlaying || stopping) return;
        if (startAt < 0f)
        {
            startAt = Time.unscaledTime;
            stageAt = startAt;
            stageFrame = Time.frameCount;
            Append("in play, active scene " + SceneManager.GetActiveScene().name);
            return;
        }
        try
        {
            switch (stage)
            {
                case 0:
                    if (!Waited(2f)) return;
                    Setup();
                    if (comb == null || reactions == null || cam == null) { Stop("missing comb, reactions or camera"); return; }
                    Next();
                    break;
                case 1:
                    if (!Waited(0.4f)) return;
                    Capture("comb");
                    reactions.ShowSweat();
                    Next();
                    break;
                case 2:
                    if (!Waited(0.15f)) return;
                    Capture("sweat");
                    Next();
                    break;
                case 3:
                    if (!Waited(1f)) return;
                    reactions.ShowSparkle();
                    Next();
                    break;
                case 4:
                    if (!Waited(0.45f)) return;
                    Capture("sparkle");
                    SaveFaces();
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
        comb = UnityEngine.Object.FindFirstObjectByType<CombCursor>();
        reactions = UnityEngine.Object.FindFirstObjectByType<CombReactions>();
        brush = UnityEngine.Object.FindFirstObjectByType<HairyBallBrush>();
        int overlays = UnityEngine.Object.FindObjectsByType<CombCursor>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        Append("comb=" + (comb != null) + " reactions=" + (reactions != null) + " brush=" + (brush != null) + " comb overlays=" + overlays
            + " Cursor.visible=" + Cursor.visible + " exclamations so far=" + (reactions != null ? reactions.ExclamationsShown : -1));
        if (comb == null || brush == null) return;
        cam = CombCursor.ViewCamera(brush);
        if (cam == null) return;
        Append("camera " + cam.name + " screen " + Screen.width + "x" + Screen.height + " ball diameter on screen " + CombCursor.BallScreenDiameter(brush).ToString("0")
            + " scale " + comb.PixelScale + " comb size " + comb.CombRect.sizeDelta);
        rt = new RenderTexture(960, 540, 24);
        cam.targetTexture = rt;
        Canvas canvas = comb.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = cam.nearClipPlane + 0.05f;
        Vector3 center = cam.WorldToScreenPoint(CombCursor.BallCenter(brush));
        comb.PinnedScreenPosition = new Vector2(center.x, center.y);
        Append("pinned comb at ball center " + center + " in 960x540, ball diameter there " + CombCursor.BallScreenDiameter(brush).ToString("0"));
    }

    static void Capture(string name)
    {
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
        tex.Apply();
        RenderTexture.active = previous;
        string path = Dir + Tag + "_" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.Destroy(tex);
        Append("render written " + path + " face " + comb.Face + " scale " + comb.PixelScale + " comb size " + comb.CombRect.sizeDelta
            + " at " + comb.CombRect.anchoredPosition + " sweat visible " + reactions.SweatVisible + " marks " + reactions.ActiveMarks
            + " sweats " + reactions.SweatsShown + " sparkles " + reactions.SparklesShown + " exclamations " + reactions.ExclamationsShown);
    }

    // 그림만 여섯 배로 키워 나란히 둔다: 보통, 당황, 웃음 얼굴, 느낌표, 땀방울, 반짝이.
    static void SaveFaces()
    {
        const int s = 6;
        Sprite[] sprites = { CombArt.Comb(CombFace.Normal), CombArt.Comb(CombFace.Panic), CombArt.Comb(CombFace.Happy), CombArt.Exclamation, CombArt.Sweat, CombArt.Sparkle };
        int width = 8, height = 0;
        foreach (Sprite sp in sprites)
        {
            width += sp.texture.width * s + 8;
            height = Mathf.Max(height, sp.texture.height * s);
        }
        height += 16;
        var fill = new Color32[width * height];
        var bg = new Color32(0x10, 0x13, 0x25, 0xFF);
        for (int i = 0; i < fill.Length; i++) fill[i] = bg;
        int x0 = 8;
        foreach (Sprite sp in sprites)
        {
            Color32[] px = sp.texture.GetPixels32();
            int w = sp.texture.width, h = sp.texture.height;
            for (int y = 0; y < h * s; y++)
                for (int x = 0; x < w * s; x++)
                {
                    Color32 c = px[(y / s) * w + x / s];
                    if (c.a == 0) continue;
                    fill[(8 + y) * width + x0 + x] = c;
                }
            x0 += w * s + 8;
        }
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.SetPixels32(fill);
        tex.Apply();
        string path = Dir + Tag + "_faces.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.Destroy(tex);
        Append("faces written " + path + " " + width + "x" + height);
    }

    static void Stop(string why)
    {
        stopping = true;
        Append("stop: " + why);
        try
        {
            if (cam != null) cam.targetTexture = null;
            if (rt != null) rt.Release();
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
            Append("log " + type + ": " + condition + " | " + (stackTrace ?? "").Split('\n')[0]);
    }

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + Environment.NewLine); }
        catch { }
    }
}
