// 주문 249의 temp 실행 확인. 가지 t249a에만 둔다. develop에 합치지 않는다.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class Order249aPlayCheck
{
    const string Marker = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\249a.marker";
    const string Report = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\249a_play.txt";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const string StateKey = "Order249a.State";

    static bool begun;
    static bool ticking;
    static double startAt = -1;
    static bool sent;
    static bool stopping;

    static Order249aPlayCheck()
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
        SceneManager.sceneLoaded += OnSceneLoaded;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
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
            SceneManager.sceneLoaded -= OnSceneLoaded;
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
        if (!sent && now - startAt > 3)
        {
            sent = true;
            SendPuzzle();
        }
        if (!stopping && now - startAt > 20)
        {
            stopping = true;
            Append("sceneCount=" + SceneManager.sceneCount);
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                Append("scene " + i + ": " + s.name + " loaded=" + s.isLoaded);
            }
            SessionState.SetInt(StateKey, 2);
            EditorApplication.isPlaying = false;
        }
    }

    static void SendPuzzle()
    {
        try
        {
            Type runnerType = null;
            Type commandType = null;
            Type invokerType = null;
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (runnerType == null) runnerType = asm.GetType("Yarn.Unity.DialogueRunner");
                if (commandType == null) commandType = asm.GetType("Yarn.Command");
                if (invokerType == null) invokerType = asm.GetType("Yarn.Unity.ActionInvoker");
            }
            Append("types: runner=" + (runnerType != null) + " command=" + (commandType != null) + " invoker=" + (invokerType != null));
            if (runnerType == null || commandType == null || invokerType == null) return;

            UnityEngine.Object[] runners = UnityEngine.Object.FindObjectsByType(runnerType, FindObjectsSortMode.None);
            Append("runners found: " + runners.Length);
            if (runners.Length == 0) return;
            MonoBehaviour host = (MonoBehaviour)runners[0];

            MethodInfo invoke = invokerType
                .GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault(m => m.Name == "Invoke" && m.GetParameters().Length == 3 && m.GetParameters()[0].ParameterType == commandType);
            if (invoke == null)
            {
                Append("ActionInvoker.Invoke(Command, MonoBehaviour, LineCancellationToken) not found");
                return;
            }

            object command = Activator.CreateInstance(commandType,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null,
                new object[] { "puzzle 1" }, null);
            object token = Activator.CreateInstance(invoke.GetParameters()[2].ParameterType);
            Append("sending puzzle 1 through ActionInvoker.Invoke on " + host.name);
            invoke.Invoke(null, new object[] { command, host, token });
            Append("sent, no synchronous exception");
        }
        catch (TargetInvocationException e)
        {
            Append("exception from invoke: " + e.InnerException);
        }
        catch (Exception e)
        {
            Append("exception: " + e);
        }
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Append("sceneLoaded: " + scene.name + " " + mode);
    }

    static void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
        {
            Append("[" + type + "] " + condition + "\n" + stackTrace);
        }
    }

    static void Append(string line)
    {
        try
        {
            File.AppendAllText(Report, line + "\n");
        }
        catch
        {
        }
    }
}
