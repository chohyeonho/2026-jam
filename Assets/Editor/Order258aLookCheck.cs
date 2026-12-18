// 주문 258의 temp 렌더 확인. 가지 t258a에만 둔다. develop에 합치지 않는다.
// HairyBallSandbox를 Play로 열고 2초 뒤 공 정면과 털이 뾰족하게 솟는 지점 하나를 가운데 둔 960x540 그림 두 장을 쓴다.
using System;
using System.IO;
using BeforeJam.HairyBall;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class Order258aLookCheck
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "fur7a";
    const string StateKey = "Orderfur7aLook.State";

    static string Marker => Folder + Tag + ".marker";
    static string Report => Folder + Tag + "_look.txt";
    static string FrontPicture => Folder + Tag + "_front.png";
    static string SpikePicture => Folder + Tag + "_spike.png";

    static bool begun;
    static bool ticking;
    static bool stopping;
    static double startAt = -1;

    static Order258aLookCheck()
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
        stopping = true;
        try
        {
            Shoot();
        }
        catch (Exception e)
        {
            Append("shoot exception: " + e);
        }
        SessionState.SetInt(StateKey, 2);
        EditorApplication.isPlaying = false;
    }

    static void Shoot()
    {
        Camera cam = Camera.main;
        ZeroFinder finder = UnityEngine.Object.FindFirstObjectByType<ZeroFinder>();
        HairRenderer hair = UnityEngine.Object.FindFirstObjectByType<HairRenderer>();
        Append("camera=" + (cam != null) + " finder=" + (finder != null) + " hair=" + (hair != null));
        if (cam == null || finder == null) return;
        foreach (Renderer r in finder.GetComponentsInChildren<Renderer>())
        {
            Material m = r.sharedMaterial;
            string shader = m != null && m.shader != null ? m.shader.name + " supported=" + m.shader.isSupported : "none";
            Append("renderer " + r.name + " material " + (m != null ? m.name : "none") + " shader " + shader);
            if (m != null && m.shader != null)
            {
                Append("  shader has errors=" + ShaderUtil.ShaderHasError(m.shader));
                foreach (var msg in ShaderUtil.GetShaderMessages(m.shader))
                    Append("  shader message " + msg.severity + ": " + msg.message + " at " + msg.file + ":" + msg.line);
            }
        }
        if (hair != null && hair.Mesh != null) Append("hair mesh vertices " + hair.Mesh.vertexCount + " indices " + hair.Mesh.GetIndexCount(0));
        var zeros = finder.Zeros;
        Append("zeros " + zeros.Count + ", index sum " + finder.IndexSum);
        for (int i = 0; i < zeros.Count; i++)
            Append("  zero " + i + " at " + V(zeros[i].position) + " index " + zeros[i].index);

        Append("camera at " + V(cam.transform.position) + " forward " + V(cam.transform.forward));
        Render(cam, FrontPicture);

        Transform ball = finder.transform;
        Vector3 local = Vector3.zero;
        float best = -2f;
        Vector3 toCamera = (cam.transform.position - ball.position).normalized;
        for (int i = 0; i < zeros.Count; i++)
        {
            if (zeros[i].index == 0) continue;
            Vector3 world = ball.TransformDirection(zeros[i].position).normalized;
            float facing = Vector3.Dot(world, toCamera);
            if (facing > best) { best = facing; local = zeros[i].position.normalized; }
        }
        if (best < -1.5f) { Append("no nonzero zero: spike render skipped"); return; }
        // 카메라는 그대로 두고 공을 돌려 그 지점을 카메라 쪽(조금 위)으로 둔다.
        Vector3 dir = ball.TransformDirection(local).normalized;
        Vector3 target = (toCamera + Vector3.up * 0.35f + cam.transform.right * 0.25f).normalized;
        ball.rotation = Quaternion.FromToRotation(dir, target) * ball.rotation;
        Append("spike view: ball turned so zero " + V(local) + " faces " + V(target));
        Render(cam, SpikePicture);
    }

    static void Render(Camera cam, string picture)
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
        File.WriteAllBytes(picture, tex.EncodeToPNG());
        UnityEngine.Object.Destroy(tex);
        rt.Release();
        Append("render written " + picture);
    }

    static void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert || type == LogType.Warning)
            Append("log " + type + ": " + condition + " | " + (stackTrace ?? "").Split('\n')[0]);
    }

    static string V(Vector3 v) => "(" + v.x.ToString("0.000") + ", " + v.y.ToString("0.000") + ", " + v.z.ToString("0.000") + ")";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + Environment.NewLine); }
        catch { }
    }
}
