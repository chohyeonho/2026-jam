// 주문 259의 temp 실행 확인. 가지 t259p에만 둔다. develop에 합치지 않는다.
// 꼴은 주문 249의 Order249aPlayCheck를 따랐다.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class Order259pPlayCheck
{
    const string Marker = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\259p.marker";
    const string Report = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\259p_play.txt";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const string StateKey = "Order259p.State";

    static bool begun;
    static bool ticking;
    static double startAt = -1;
    static bool sent;
    static bool finishCalled;
    static bool stopping;
    static int errors;

    static Order259pPlayCheck()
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
        SceneManager.sceneUnloaded += OnSceneUnloaded;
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
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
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
        if (!finishCalled && now - startAt > 14)
        {
            finishCalled = true;
            Append("before Finish: errors so far=" + errors);
            LogScenes();
            Append("PuzzleFlow.IsRunning=" + BeforeJam.Flow.PuzzleFlow.IsRunning + " Number=" + BeforeJam.Flow.PuzzleFlow.Number);
            Append("puzzle_cleared before Finish: " + ReadCleared());
            try
            {
                BeforeJam.Flow.PuzzleFlow.Finish(true);
                Append("called PuzzleFlow.Finish(true)");
            }
            catch (Exception e)
            {
                Append("Finish threw: " + e);
            }
        }
        if (!stopping && now - startAt > 26)
        {
            stopping = true;
            Append("after Finish:");
            LogScenes();
            Append("PuzzleFlow.IsRunning=" + BeforeJam.Flow.PuzzleFlow.IsRunning + " LastCleared=" + BeforeJam.Flow.PuzzleFlow.LastCleared);
            Append("puzzle_cleared after Finish: " + ReadCleared());
            Append("errors total=" + errors);
            SessionState.SetInt(StateKey, 2);
            EditorApplication.isPlaying = false;
        }
    }

    static void LogScenes()
    {
        Append("sceneCount=" + SceneManager.sceneCount);
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene s = SceneManager.GetSceneAt(i);
            Append("scene " + i + ": " + s.name + " loaded=" + s.isLoaded);
        }
    }

    static Type FindType(string name)
    {
        foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type t = asm.GetType(name);
            if (t != null) return t;
        }
        return null;
    }

    static string ReadCleared()
    {
        try
        {
            Type runnerType = FindType("Yarn.Unity.DialogueRunner");
            if (runnerType == null) return "no runner type";
            UnityEngine.Object[] runners = UnityEngine.Object.FindObjectsByType(runnerType, FindObjectsSortMode.None);
            if (runners.Length == 0) return "no runner";
            object storage = runnerType.GetProperty("VariableStorage").GetValue(runners[0]);
            if (storage == null) return "no storage";
            MethodInfo tryGet = storage.GetType().GetMethods()
                .First(m => m.Name == "TryGetValue" && m.IsGenericMethodDefinition && m.GetParameters().Length == 2)
                .MakeGenericMethod(typeof(bool));
            object[] args = new object[] { "$puzzle_cleared", false };
            object found = tryGet.Invoke(storage, args);
            return "found=" + found + " value=" + args[1];
        }
        catch (Exception e)
        {
            return "read failed: " + e.Message;
        }
    }

    static void SendPuzzle()
    {
        try
        {
            Type runnerType = FindType("Yarn.Unity.DialogueRunner");
            Type commandType = FindType("Yarn.Command");
            Type invokerType = FindType("Yarn.Unity.ActionInvoker");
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
                new object[] { "puzzle 2" }, null);
            object token = Activator.CreateInstance(invoke.GetParameters()[2].ParameterType);
            Append("sending puzzle 2 through ActionInvoker.Invoke on " + host.name);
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

    static void OnSceneUnloaded(Scene scene)
    {
        Append("sceneUnloaded: " + scene.name);
    }

    static void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
        {
            errors++;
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
