// 주문 274의 temp 확인. 가지 tbct에만 둔다. develop에 합치지 않는다.
// BallCatSandbox를 Play로 열고 가만히 있을 때, 꼬리가 나온 뒤, 공을 y축으로 60도 돌린 뒤 세 장을 화면 최종 그림으로 찍는다.
using System;
using System.IO;
using BeforeJam.HairyBall;
using BeforeJam.HairyBall.Comb;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class OrderBctCatCheck
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "bct1";
    const string ScenePath = "Assets/Scenes/BallCatSandbox.unity";
    const string StateKey = "Order" + Tag + "Cat.State";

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
    static BallCatParts parts;

    static OrderBctCatCheck()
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
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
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
                    parts = UnityEngine.Object.FindAnyObjectByType<BallCatParts>();
                    Append("BallCatParts attached=" + (parts != null) + " Screen " + Screen.width + "x" + Screen.height);
                    PlaceComb();
                    Next(1);
                    return;
                case 1:
                    if (frames < 4) return;
                    Capture("still");
                    Next(2);
                    return;
                case 2:
                    if (frames < 4) return;
                    if (parts != null) parts.ShowTailForCheck();
                    Append("ShowTailForCheck called=" + (parts != null));
                    Next(3);
                    return;
                case 3:
                    if (frames < 30) return;
                    Capture("tail");
                    Next(4);
                    return;
                case 4:
                    if (frames < 4) return;
                    if (parts != null) parts.transform.Rotate(Vector3.up, 60f, Space.World);
                    Next(5);
                    return;
                case 5:
                    if (frames < 10) return;
                    Capture("side");
                    Next(6);
                    return;
                case 6:
                    if (frames < 30) return;
                    Shrink("still");
                    Shrink("tail");
                    Shrink("side");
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

    // 빗을 전의 그림(fin1)과 같은 자리, 공 위쪽에 둔다. 없으면 적고 넘어간다.
    static void PlaceComb()
    {
        CombCursor cursor = UnityEngine.Object.FindFirstObjectByType<CombCursor>();
        HairyBallBrush brush = cursor != null ? cursor.Brush : null;
        Camera cam = brush != null ? CombCursor.ViewCamera(brush) : null;
        Append("cursor=" + (cursor != null) + " brush=" + (brush != null) + " camera=" + (cam != null));
        if (cursor == null || brush == null || cam == null) return;
        Vector3 c = cam.WorldToScreenPoint(CombCursor.BallCenter(brush));
        float diameter = CombCursor.BallScreenDiameter(brush);
        cursor.PlaceForCheck(new Vector2(c.x, c.y + diameter * 0.25f), Vector2.zero);
        Append("ball center (" + c.x.ToString("0.0") + ", " + c.y.ToString("0.0") + ") ball diameter " + diameter.ToString("0.0"));
    }

    static void Capture(string name)
    {
        string line = "shot " + name + ": frame " + Time.frameCount + " parts=" + (parts != null);
        if (parts != null)
        {
            Transform ball = parts.transform;
            line += " ball '" + ball.name + "' localScale " + V(ball.localScale) + " euler " + V(ball.eulerAngles) + " pos " + V(ball.position);
            line += " | ears " + Part(parts.Ears, ball);
            line += " | tail " + Part(parts.Tail, ball) + " IsTailShown " + parts.IsTailShown + " TailScale " + parts.TailScale.ToString("0.00");
            if (parts.Tail != null)
            {
                Vector3 local = parts.Tail.transform.localPosition;
                Vector3 world = parts.Tail.transform.position - ball.position;
                line += " tail dir local " + V(local.normalized) + " world " + V(world.normalized);
            }
            line += " look: bodyScale " + parts.look.bodyScale.ToString("0.00");
        }
        Append(line);
        ScreenCapture.CaptureScreenshot(Shot(name));
    }

    static string Part(GameObject part, Transform ball)
    {
        if (part == null) return "null";
        var r = part.GetComponent<MeshRenderer>();
        var f = part.GetComponent<MeshFilter>();
        string s = "active " + part.activeInHierarchy + " localScale " + V(part.transform.localScale) + " localPos " + V(part.transform.localPosition);
        if (r != null) s += " renderer " + r.enabled + " material " + (r.sharedMaterial != null ? r.sharedMaterial.name + " / " + r.sharedMaterial.shader.name : "null");
        if (f != null && f.sharedMesh != null) s += " mesh verts " + f.sharedMesh.vertexCount + " bounds center " + V(f.sharedMesh.bounds.center) + " size " + V(f.sharedMesh.bounds.size);
        return s;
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

    static string V(Vector3 v) => "(" + v.x.ToString("0.00") + ", " + v.y.ToString("0.00") + ", " + v.z.ToString("0.00") + ")";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); }
        catch (Exception) { }
    }
}
