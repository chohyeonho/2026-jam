// 주문 259의 temp 실행 확인. 가지 tcat3a에만 둔다. develop에 합치지 않는다.
// HairyCatSandbox를 Play로 열고 2초 뒤 그림을 찍은 다음, 꼬리에서 가장 먼 털이 뾰족하게 솟는 지점을 잡아 꼬리 쪽으로 2도씩 끈다.
using System;
using System.Collections.Generic;
using System.IO;
using BeforeJam.HairyBall;
using BeforeJam.HairyCat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class Ordercat3aPlayCheck
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Marker = Folder + "cat3a.marker";
    const string Report = Folder + "cat3a_play.txt";
    const string StateKey = "Ordercat3a.State";
    const float StepDegrees = 2f;
    const double DragSeconds = 60;

    static bool begun;
    static bool ticking;
    static bool stopping;
    static bool shot;
    static double startAt = -1;
    static double dragAt = -1;
    static double clearedAt = -1;
    static int lastFrame = -1;
    static int step;
    static int grabs;
    static int logged;
    static HairSurface surface;
    static HairyBallBrush brush;
    static ZeroFinder finder;
    static HairyBallGoal goal;

    static Ordercat3aPlayCheck()
    {
        int state = SessionState.GetInt(StateKey, 0);
        if (state == 1 && EditorApplication.isPlayingOrWillChangePlaymode)
        {
            StartPlayWatch();
            return;
        }
        if ((state == 1 || state == 2) && !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            SessionState.SetInt(StateKey, 3);
            Append("back in edit mode after reload: isPlaying=" + EditorApplication.isPlaying);
            return;
        }
        if (state != 0) return;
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
            string[] guids = AssetDatabase.FindAssets("HairyCatSandbox t:Scene");
            if (guids.Length == 0) { Append("no HairyCatSandbox scene found"); return; }
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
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

    static void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        if (logged >= 20) return;
        logged++;
        Append("log " + type + ": " + condition);
    }

    static void PlayTick()
    {
        if (!EditorApplication.isPlaying || stopping) return;
        try
        {
            Tick();
        }
        catch (Exception e)
        {
            Append("tick failed: " + e);
            Stop();
        }
    }

    static void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        if (startAt < 0) { startAt = now; return; }
        if (!shot)
        {
            if (now - startAt < 2) return;
            shot = true;
            GameObject ball = GameObject.Find("CatHairBall");
            if (ball == null) { Append("no CatHairBall"); Stop(); return; }
            surface = ball.GetComponent<HairSurface>();
            brush = ball.GetComponent<HairyBallBrush>();
            finder = ball.GetComponent<ZeroFinder>();
            goal = ball.GetComponent<HairyBallGoal>();
            if (surface == null || brush == null || finder == null || goal == null)
            {
                Append("missing component: surface " + (surface != null) + " brush " + (brush != null) + " finder " + (finder != null) + " goal " + (goal != null));
                Stop();
                return;
            }
            Append("center " + surface.Center.ToString("F3") + " radius " + surface.Radius.ToString("F3"));
            Append("tailDirection " + surface.Tail.ToString("F3") + " goal tail " + goal.TailDirection.ToString("F3"));
            Append("parts:\n" + surface.Report);
            IReadOnlyList<Zero> zeros = finder.Zeros;
            Append("zeros " + (zeros != null ? zeros.Count : -1) + " farthest " + goal.FarthestDegrees.ToString("F1"));
            if (zeros != null)
                for (int i = 0; i < zeros.Count; i++)
                    Append("zero " + i + " index " + zeros[i].index + " at " + zeros[i].position.ToString("F3")
                        + " tail angle " + Vector3.Angle(zeros[i].position, surface.Tail).ToString("F1"));
            Camera cam = Camera.main;
            if (cam == null) { Append("no main camera"); Stop(); return; }
            Vector3 c = surface.Center;
            Shoot(cam, c, new Vector3(0f, 0.25f, -2f), "cat3a_cat_front.png");
            Shoot(cam, c, new Vector3(2f, 0.3f, 0.6f), "cat3a_cat_side.png");
            Shoot(cam, c, cam.transform.position - c, "cat3a_cat_play.png");
            dragAt = now;
            return;
        }

        if (clearedAt >= 0)
        {
            if (now - clearedAt < 1) return;
            Camera cam = Camera.main;
            if (cam != null) Shoot(cam, surface.Center, new Vector3(2f, 0.3f, 0.6f), "cat3a_cat_cleared.png");
            Stop();
            return;
        }
        if (goal.IsCleared)
        {
            clearedAt = now;
            Append("Cleared after " + (now - dragAt).ToString("F1") + "s, steps " + step + ", grabs " + grabs);
            return;
        }
        if (now - dragAt > DragSeconds)
        {
            Append("no Cleared in 60s: farthest " + goal.FarthestDegrees.ToString("F1") + " progress " + goal.Progress.ToString("F2")
                + " steps " + step + " grabs " + grabs);
            Stop();
            return;
        }
        if (Time.frameCount == lastFrame) return;
        lastFrame = Time.frameCount;

        Vector3 tail = surface.Tail;
        if (brush.IsGrabbing && Vector3.Angle(brush.GrabbedZero, tail) < 3f) brush.EndStroke();
        if (!brush.IsGrabbing)
        {
            IReadOnlyList<Zero> zeros = finder.Zeros;
            if (zeros == null) return;
            int best = -1;
            float far = -1f;
            for (int i = 0; i < zeros.Count; i++)
            {
                if (zeros[i].index == 0) continue;
                float angle = Vector3.Angle(zeros[i].position, tail);
                if (angle > far) { far = angle; best = i; }
            }
            if (best < 0) return;
            bool grabbed = brush.BeginStroke(zeros[best].position);
            grabs++;
            if (grabs <= 10) Append("grab " + grabs + " at angle " + far.ToString("F1") + " grabbed " + grabbed);
            if (!brush.IsGrabbing) return;
        }
        Vector3 current = brush.GrabbedZero.normalized;
        Vector3 next = Vector3.RotateTowards(current, tail, StepDegrees * Mathf.Deg2Rad, 0f).normalized;
        brush.Stroke(current, next);
        step++;
        if (step % 20 == 0)
            Append("step " + step + " farthest " + goal.FarthestDegrees.ToString("F1") + " progress " + goal.Progress.ToString("F2")
                + " grabbing " + brush.IsGrabbing);
    }

    static void Shoot(Camera cam, Vector3 center, Vector3 offset, string fileName)
    {
        Vector3 oldPosition = cam.transform.position;
        Quaternion oldRotation = cam.transform.rotation;
        RenderTexture oldTarget = cam.targetTexture;
        RenderTexture rt = new RenderTexture(960, 540, 24);
        Texture2D tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
        try
        {
            cam.transform.position = center + offset;
            cam.transform.LookAt(center);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Folder + fileName, tex.EncodeToPNG());
            Append("wrote " + fileName);
        }
        catch (Exception e)
        {
            Append("shoot failed " + fileName + ": " + e);
        }
        finally
        {
            RenderTexture.active = null;
            cam.targetTexture = oldTarget;
            cam.transform.SetPositionAndRotation(oldPosition, oldRotation);
            UnityEngine.Object.Destroy(tex);
            rt.Release();
            UnityEngine.Object.Destroy(rt);
        }
    }

    static void Stop()
    {
        if (stopping) return;
        stopping = true;
        SessionState.SetInt(StateKey, 2);
        Append("stopping play");
        EditorApplication.isPlaying = false;
    }

    static void Append(string line)
    {
        try
        {
            File.AppendAllText(Report, DateTime.Now.ToString("HH:mm:ss") + " " + line + "\n");
        }
        catch (Exception)
        {
        }
    }
}
