// 주문 256의 temp 실행 확인. 가지 t256a에만 둔다. develop에 합치지 않는다.
// 꼴은 주문 249의 Order249aPlayCheck.cs를 따른다.
using System;
using System.IO;
using System.Text;
using BeforeJam.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class Order256aPlayCheck
{
    const string Marker = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\256a.marker";
    const string Report = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\256a_play.txt";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const string StateKey = "Order256a.State";

    static bool begun;
    static bool ticking;
    static double startAt = -1;
    static int step;
    static string before;

    static Order256aPlayCheck()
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
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Append("opened " + SceneManager.GetActiveScene().path);
        }
        catch (Exception e)
        {
            Append("open failed: " + e);
            return;
        }
        Watch();
        SessionState.SetInt(StateKey, 1);
        EditorApplication.isPlaying = true;
    }

    static void Watch()
    {
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    static void StartPlayWatch()
    {
        if (ticking) return;
        ticking = true;
        Watch();
        EditorApplication.update -= PlayTick;
        EditorApplication.update += PlayTick;
    }

    static void OnPlayModeChanged(PlayModeStateChange change)
    {
        Append("play mode: " + change);
        if (change == PlayModeStateChange.EnteredPlayMode && SessionState.GetInt(StateKey, 0) == 1)
        {
            StartPlayWatch();
        }
        if (change == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetInt(StateKey, 3);
            EditorApplication.update -= PlayTick;
            Application.logMessageReceived -= OnLog;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            Append("back in edit mode: isPlaying=" + EditorApplication.isPlaying);
        }
    }

    static void PlayTick()
    {
        if (!EditorApplication.isPlaying) return;
        double now = EditorApplication.timeSinceStartup;
        if (startAt < 0)
        {
            startAt = now;
            Append("in play, active scene " + SceneManager.GetActiveScene().name);
        }
        double t = now - startAt;
        try
        {
            if (step == 0 && t > 4)
            {
                step = 1;
                before = Describe();
                Append("before pause: IsPaused=" + PauseMenu.IsPaused + " timeScale=" + Time.timeScale + " | " + before);
                PauseMenu.SetPaused(true);
                Append("after SetPaused(true): IsPaused=" + PauseMenu.IsPaused + " timeScale=" + Time.timeScale + " | " + Describe());
            }
            else if (step == 1 && t > 5)
            {
                step = 2;
                PauseMenu.SetPaused(false);
                Append("right after SetPaused(false), before that frame's LateUpdate: IsPaused=" + PauseMenu.IsPaused + " timeScale=" + Time.timeScale + " | " + Describe());
            }
            else if (step == 2 && t > 6)
            {
                step = 3;
                string after = Describe();
                Append("after resume: IsPaused=" + PauseMenu.IsPaused + " timeScale=" + Time.timeScale + " | " + after);
                Append("same as before pause: " + (after == before));
            }
        }
        catch (Exception e)
        {
            Append("check failed: " + e);
            step = 3;
        }

        if ((step >= 3 && t > 7) || t > 30)
        {
            EditorApplication.update -= PlayTick;
            Append("stopping play");
            SessionState.SetInt(StateKey, 2);
            EditorApplication.isPlaying = false;
        }
    }

    static string Describe()
    {
        var text = new StringBuilder();
        int count = 0;
        foreach (Yarn.Unity.LineAdvancer advancer in UnityEngine.Object.FindObjectsByType<Yarn.Unity.LineAdvancer>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
        {
            count++;
            text.Append(advancer.gameObject.name).Append(" LineAdvancer=").Append(advancer.enabled);
            var keys = advancer.GetComponent<Yarn.Unity.LineAdvancerInput.KeyCodes>();
            if (keys != null) text.Append(" KeyCodes=").Append(keys.enabled);
            var axes = advancer.GetComponent<Yarn.Unity.LineAdvancerInput.LegacyInputAxes>();
            if (axes != null) text.Append(" LegacyInputAxes=").Append(axes.enabled);
            var actions = advancer.GetComponent<Yarn.Unity.LineAdvancerInput.InputActions>();
            if (actions != null) text.Append(" InputActions=").Append(actions.enabled);
            text.Append("; ");
        }
        text.Insert(0, "LineAdvancers=" + count + ": ");
        return text.ToString();
    }

    static void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
        {
            Append(type + ": " + condition + (type == LogType.Exception ? Environment.NewLine + stackTrace : string.Empty));
        }
    }

    static void Append(string line)
    {
        try
        {
            File.AppendAllText(Report, line + Environment.NewLine);
        }
        catch (Exception)
        {
        }
    }
}
