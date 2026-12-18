// 주문 258의 temp 렌더 확인. 가지 tscn에만 둔다. develop에 합치지 않는다.
// HairyBallSandbox를 Play로 열고 빗기 전, 빗는 중, 꼬리에 닿은 뒤 세 장을 씬의 게임 카메라로 960x540에 찍는다.
using System;
using System.IO;
using System.Reflection;
using BeforeJam.HairyBall;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class OrderSty1LookCheck
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Tag = "dot1";
    const string StateKey = "Order" + Tag + "Look.State";
    const string SettingsPath = "Assets/ScriptableObjects/HairyBall/HairyBallSettings.asset";
    const float StepDegrees = 2f;
    const double DragSeconds = 40;

    static string Marker => Folder + Tag + ".marker";
    static string Report => Folder + Tag + "_look.txt";

    static bool begun;
    static bool ticking;
    static bool stopping;
    static double startAt = -1;
    static double phaseAt = -1;
    static int phase;
    static int lastFrame = -1;
    static int step;
    static float firstAngle;
    static Camera cam;
    static HairyBallBrush brush;
    static ZeroFinder finder;
    static HairyBallGoal goal;
    static HairyBallSettings settings;
    static Vector3 tail;

    static OrderSty1LookCheck()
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
        double now = EditorApplication.timeSinceStartup;
        if (startAt < 0)
        {
            startAt = now;
            Append("in play, active scene " + SceneManager.GetActiveScene().name);
        }
        try
        {
            if (phase == 0)
            {
                if (now - startAt < 1) return; if (!pixelOn) { pixelOn = true; PixelOn(); } if (now - startAt < 2) return;
                Setup();
                if (cam == null || finder == null) { Stop("missing camera or finder"); return; }
                LogRaster("at shot"); Shot("before"); ScreenCapture.CaptureScreenshot(Folder + Tag + "_before_screen.png"); Append("screen capture asked, Screen " + Screen.width + "x" + Screen.height);
                PixelShot();
                if (brush == null || settings == null) { Stop("missing brush or settings"); return; }
                if (Farthest(out Vector3 far))
                {
                    firstAngle = Vector3.Angle(far, tail);
                    bool grabbed = brush.BeginStroke(far);
                    Append("BeginStroke at farthest " + V(far) + " angle " + firstAngle.ToString("0.0") + " grabbed=" + grabbed);
                }
                else Append("no nonzero zero to grab");
                phase = 1;
                phaseAt = now;
                lastFrame = Time.frameCount;
                return;
            }
            if (Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            if (phase == 1)
            {
                // 잡은 채 꼬리 쪽으로 절반쯤 끈다.
                bool half = brush.IsGrabbing && Vector3.Angle(brush.GrabbedZero, tail) <= firstAngle * 0.5f;
                if (half || !brush.IsGrabbing || now - phaseAt > 15)
                {
                    Append("combing stop: half=" + half + " grabbing=" + brush.IsGrabbing + " step " + step);
                    phase = 2;
                    phaseAt = now;
                    return;
                }
                Vector3 from = brush.GrabbedZero.normalized;
                Vector3 to = Vector3.RotateTowards(from, tail, StepDegrees * Mathf.Deg2Rad, 0f).normalized;
                brush.Stroke(from, to);
                step++;
                return;
            }
            if (phase == 2)
            {
                // 잡은 채 몇 프레임 둔 뒤, EndStroke 전에 찍는다.
                if (now - phaseAt < 0.5) return;
                Shot("combing");
                phase = 3;
                phaseAt = now;
                return;
            }
            if (phase == 3)
            {
                if (goal != null && goal.IsCleared)
                {
                    Append("Cleared after " + (now - phaseAt).ToString("0.0") + "s, step " + step);
                    phase = 4;
                    phaseAt = now;
                    return;
                }
                if (now - phaseAt > DragSeconds)
                {
                    Append("no Cleared within " + DragSeconds + "s, step " + step);
                    phase = 4;
                    phaseAt = now;
                    return;
                }
                DragStep();
                return;
            }
            if (phase == 4)
            {
                if (now - phaseAt < 1.0) return;
                Shot("tail");
                Stop("done");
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
        cam = Camera.main;
        brush = UnityEngine.Object.FindFirstObjectByType<HairyBallBrush>();
        finder = UnityEngine.Object.FindFirstObjectByType<ZeroFinder>();
        goal = UnityEngine.Object.FindFirstObjectByType<HairyBallGoal>();
        settings = AssetDatabase.LoadAssetAtPath<HairyBallSettings>(SettingsPath);
        Append("camera=" + (cam != null) + " brush=" + (brush != null) + " finder=" + (finder != null) + " goal=" + (goal != null) + " settings=" + (settings != null));
        if (settings != null)
        {
            tail = HairyBallGoal.TailOf(settings).normalized;
            Append("tailDirection=" + V(tail) + " goalRadius=" + settings.goalRadiusDegrees);
        }
        if (cam != null)
        {
            Append("camera at " + V(cam.transform.position) + " forward " + V(cam.transform.forward) + " ortho=" + cam.orthographic + " pixel " + cam.pixelWidth + "x" + cam.pixelHeight);
            foreach (Component c in cam.GetComponents<Component>())
            {
                if (c == null) continue;
                Type t = c.GetType();
                Append("camera component " + t.FullName);
                if (t.Name == "RasterRendererSwitch" || t.Name == "UniversalAdditionalCameraData") Dump(c, t);
            }
        }
        var pipeline = GraphicsSettings.currentRenderPipeline;
        Append("render pipeline asset " + (pipeline != null ? pipeline.name : "none"));
        foreach (MonoBehaviour mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (mb == null) continue;
            Append("behaviour " + mb.GetType().FullName + " on " + mb.gameObject.name + " active=" + mb.gameObject.activeInHierarchy + " enabled=" + mb.enabled);
        }
        foreach (Renderer r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Material m = r.sharedMaterial;
            string shader = m != null && m.shader != null ? m.shader.name + " supported=" + m.shader.isSupported + " errors=" + ShaderUtil.ShaderHasError(m.shader) : "none";
            Append("renderer " + r.name + " active=" + r.gameObject.activeInHierarchy + " enabled=" + r.enabled + " material " + (m != null ? m.name : "none") + " shader " + shader);
            if (m != null && m.shader != null)
                foreach (var msg in ShaderUtil.GetShaderMessages(m.shader))
                    Append("  shader message " + msg.severity + ": " + msg.message + " at " + msg.file + ":" + msg.line);
        }
    }

    static bool pixelOn;

    static object Member(object target, Type t, string name)
    {
        BindingFlags f = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        try
        {
            PropertyInfo p = t.GetProperty(name, f);
            if (p != null) return p.GetValue(target);
            FieldInfo fi = t.GetField(name, f);
            if (fi != null) return fi.GetValue(target);
        }
        catch (Exception e) { return "error " + e.GetType().Name; }
        return "no member " + name;
    }

    // RasterCellsRendererFeature.Loaded의 수와 각 Mode를 적는다.
    static void LogRaster(string when)
    {
        try
        {
            Type ft = null;
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = asm.GetTypes(); } catch (Exception) { continue; }
                foreach (Type t in types) if (t.Name == "RasterCellsRendererFeature") { ft = t; break; }
                if (ft != null) break;
            }
            if (ft == null) { Append("raster " + when + ": no RasterCellsRendererFeature type"); return; }
            object loaded = Member(null, ft, "Loaded");
            int count = 0;
            if (loaded is System.Collections.IEnumerable list)
                foreach (object item in list)
                {
                    count++;
                    Append("raster " + when + ": feature " + item + " Mode=" + (item != null ? Member(item, item.GetType(), "Mode") : "null") + " isActive=" + (item != null ? Member(item, item.GetType(), "isActive") : "null"));
                }
            else Append("raster " + when + ": Loaded is " + (loaded == null ? "null" : loaded.ToString()));
            Append("raster " + when + ": Loaded.Count=" + count);
        }
        catch (Exception e) { Append("raster log exception: " + e); }
    }

    // 카메라의 RasterRendererSwitch에 ShowPixel()을 다시 부른다.
    static void PixelOn()
    {
        try
        {
            LogRaster("before ShowPixel");
            Camera c = Camera.main;
            if (c == null) { Append("pixel on: no main camera"); return; }
            bool found = false;
            foreach (MonoBehaviour mb in c.GetComponents<MonoBehaviour>())
            {
                if (mb == null || mb.GetType().Name != "RasterRendererSwitch") continue;
                found = true;
                MethodInfo m = mb.GetType().GetMethod("ShowPixel", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                if (m == null) { Append("pixel on: no ShowPixel method"); continue; }
                m.Invoke(mb, null);
                Append("pixel on: ShowPixel called, enabled=" + mb.enabled);
            }
            if (!found) Append("pixel on: no RasterRendererSwitch on " + c.name);
            LogRaster("after ShowPixel");
        }
        catch (Exception e) { Append("pixel on exception: " + e); }
    }

    static void Dump(Component c, Type t)
    {
        BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        foreach (FieldInfo f in t.GetFields(flags))
        {
            object value;
            try { value = f.GetValue(c); } catch (Exception e) { value = "error " + e.GetType().Name; }
            Append("  field " + f.Name + " = " + (value == null ? "null" : value.ToString()));
        }
    }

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
                if (!grabbed) return;
            }
            else return;
        }
        Vector3 from = brush.GrabbedZero.normalized;
        Vector3 to = Vector3.RotateTowards(from, tail, StepDegrees * Mathf.Deg2Rad, 0f).normalized;
        brush.Stroke(from, to);
        step++;
    }

    static void Shot(string name)
    {
        var zeros = finder.Zeros;
        Append("shot " + name + ": zeros " + zeros.Count + ", index sum " + finder.IndexSum + ", step " + step
            + (goal != null ? ", progress " + goal.Progress.ToString("0.000") + " farthest " + goal.FarthestDegrees.ToString("0.0") + " cleared " + goal.IsCleared : "")
            + (brush != null ? ", grabbing " + brush.IsGrabbing : ""));
        for (int i = 0; i < zeros.Count; i++)
            Append("  zero " + i + " at " + V(zeros[i].position) + " index " + zeros[i].index + " angle to tail " + Vector3.Angle(zeros[i].position, tail).ToString("0.0"));
        foreach (Renderer r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Append("  renderer " + r.name + " active=" + r.gameObject.activeInHierarchy + " enabled=" + r.enabled);
        string picture = Folder + Tag + "_" + name + ".png";
        var rt = new RenderTexture(960, 540, 24);
        var old = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        Save(rt, picture);
        cam.targetTexture = old;
        rt.Release();
    }

    // 픽셀화가 걸린 그림을 얻어 본다: 렌더 파이프라인의 렌더 요청으로 찍는다.
    static void PixelShot()
    {
        string picture = Folder + Tag + "_pixel.png";
        try
        {
            var rt = new RenderTexture(960, 540, 24);
            var request = new RenderPipeline.StandardRequest();
            request.destination = rt;
            bool supported = RenderPipeline.SupportsRenderRequest(cam, request);
            Append("pixel shot: StandardRequest supported=" + supported);
            if (supported)
            {
                RenderPipeline.SubmitRenderRequest(cam, request);
                Save(rt, picture);
            }
            rt.Release();
        }
        catch (Exception e)
        {
            Append("pixel shot exception: " + e);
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

    static string V(Vector3 v) => "(" + v.x.ToString("0.000") + ", " + v.y.ToString("0.000") + ", " + v.z.ToString("0.000") + ")";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + Environment.NewLine); }
        catch { }
    }
}
