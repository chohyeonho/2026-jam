// order 289 temp check, branch tonestage only, never merged.
// Follows Assets/Editor/Tests/ScriptShots.cs of origin/tscript of this repository: opens VNMain in Play, walks the dialogue from Start line by line
// (first option), ends the minigame as cleared when <<puzzle>> opens it, and goes on to the end of Ending. Writes each node and line to a file.
// call: unity-test <worktree> EditMode OneStageRun TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BeforeJam.Flow;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Yarn.Unity;

public class OneStageRun
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const string EndText = "상쾌한 아침이다";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string Report => Folder + "한층_돌린줄.txt";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static string Head()
    {
        try
        {
            string git = Path.Combine(Directory.GetParent(Application.dataPath).FullName, ".git");
            string dir = git;
            if (File.Exists(git))
            {
                string t = File.ReadAllText(git).Trim();
                if (t.StartsWith("gitdir:")) dir = t.Substring(7).Trim();
            }
            string head = File.ReadAllText(Path.Combine(dir, "HEAD")).Trim();
            return head.Length >= 40 && !head.StartsWith("ref:") ? head.Substring(0, 7) : head;
        }
        catch (Exception e) { return "HEAD unread: " + e.Message; }
    }

    static void OnLog(string condition, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            Append("LOG " + type + ": " + condition);
    }

    static IEnumerator Wait(double seconds)
    {
        double t = EditorApplication.timeSinceStartup;
        while (EditorApplication.timeSinceStartup - t < seconds) yield return null;
    }

    static object Get(object o, string name)
    {
        if (o == null) return null;
        Type t = o.GetType();
        while (t != null)
        {
            PropertyInfo p = t.GetProperty(name, Any | BindingFlags.DeclaredOnly);
            if (p != null) { try { return p.GetValue(o); } catch (Exception) { return null; } }
            FieldInfo f = t.GetField(name, Any | BindingFlags.DeclaredOnly);
            if (f != null) return f.GetValue(o);
            t = t.BaseType;
        }
        return null;
    }

    static string CurrentNode(DialogueRunner runner)
    {
        object d = Get(runner, "Dialogue");
        return Get(d, "CurrentNode") as string;
    }

    static MonoBehaviour FindPresenter()
    {
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (m == null) continue;
            if (Get(m, "lineText") is TMP_Text) return m;
        }
        return null;
    }

    static List<MonoBehaviour> Options()
    {
        var list = new List<MonoBehaviour>();
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (m != null && m.GetType().Name == "OptionItem") list.Add(m);
        return list.OrderBy(m => m.transform.GetSiblingIndex()).ToList();
    }

    static string Plain(string s) => s == null ? "" : Regex.Replace(s, "<[^>]*>", "");

    static string LoadedScenes()
    {
        var names = new List<string>();
        for (int i = 0; i < SceneManager.sceneCount; i++) names.Add(SceneManager.GetSceneAt(i).name);
        return string.Join(", ", names);
    }

    // Walks the running dialogue. Returns nothing: everything goes to the file. restartAt, when given, stops the dialogue and starts it at that node first.
    static IEnumerator Walk(DialogueRunner runner, string restartAt)
    {
        MethodInfo next = runner.GetType().GetMethod("RequestNextLine", Type.EmptyTypes);
        if (restartAt != null)
        {
            Append("== restart at " + restartAt + " (running " + runner.IsDialogueRunning + " node " + CurrentNode(runner) + ")");
            if (PuzzleFlow.IsRunning) { PuzzleFlow.Finish(true); yield return Wait(3); }
            for (int s = 0; s < 8 && runner.IsDialogueRunning; s++)
            {
                runner.Stop();
                yield return Wait(0.7);
                if (runner.IsDialogueRunning && next != null) { try { next.Invoke(runner, null); } catch (Exception) { } yield return Wait(0.3); }
            }
            Append("running after stop " + runner.IsDialogueRunning);
            yield return Wait(0.5);
            try { runner.StartDialogue(restartAt); }
            catch (Exception e) { Append("StartDialogue threw " + e); yield break; }
            yield return Wait(2);
        }

        MonoBehaviour presenter = FindPresenter();
        TMP_Text lineText = Get(presenter, "lineText") as TMP_Text;
        TMP_Text nameText = Get(presenter, "characterNameText") as TMP_Text;
        Append("presenter " + (presenter == null ? "none" : presenter.GetType().FullName) + " RequestNextLine " + (next != null) + " running " + runner.IsDialogueRunning);
        if (lineText == null || next == null) { Append("-- stuck: no presenter or no RequestNextLine"); yield break; }

        string prev = "", node = null;
        int lines = 0, idle = 0;
        var visited = new List<string>();
        bool entered23 = false, reached = false;
        for (int a = 0; a < 260; a++)
        {
            yield return Wait(1.0);
            string cn = CurrentNode(runner);
            if (cn != null && cn != node)
            {
                node = cn;
                visited.Add(cn);
                Append("== node " + cn);
                if (cn.StartsWith("Floor2") || cn.StartsWith("Floor3"))
                {
                    entered23 = true;
                    Append("!! 2층 또는 3층 노드에 들어갔다: " + cn);
                }
            }

            if (PuzzleFlow.IsRunning)
            {
                yield return Wait(4);
                Append("-- puzzle " + PuzzleFlow.Number + " is open (node " + CurrentNode(runner) + ", scenes " + LoadedScenes() + "). the test ends it as cleared");
                if (PuzzleFlow.Number != 1) { entered23 = true; Append("!! 2층 또는 3층 퍼즐이 열렸다: puzzle " + PuzzleFlow.Number); }
                PuzzleFlow.Finish(true);
                yield return Wait(4);
                Append("-- after the puzzle: scenes " + LoadedScenes() + " node " + CurrentNode(runner));
                idle = 0;
                continue;
            }

            if (!runner.IsDialogueRunning) { Append("-- stopped: dialogue not running after " + lines + " lines"); break; }

            List<MonoBehaviour> options = Options();
            if (options.Count > 0)
            {
                Append("  options " + options.Count + ": " + string.Join(" / ", options.Select(o => Plain(o.GetComponentInChildren<TMP_Text>() != null ? o.GetComponentInChildren<TMP_Text>().text : "?"))));
                MonoBehaviour first = options[0];
                MethodInfo pick = first.GetType().GetMethod("InvokeOptionSelected", Any, null, Type.EmptyTypes, null);
                if (pick != null) { pick.Invoke(first, null); Append("  picked first by InvokeOptionSelected"); }
                else
                {
                    bool ok = ExecuteEvents.Execute(first.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                    Append("  picked first by submit " + ok);
                    if (!ok) { Append("-- stuck: no way to pick an option"); break; }
                }
                yield return Wait(1.5);
                idle = 0;
                continue;
            }

            string text = lineText.gameObject.activeInHierarchy ? Plain(lineText.text) : "";
            string who = nameText != null && nameText.gameObject.activeInHierarchy ? Plain(nameText.text) : "";
            string cur = who + "|" + text;
            if (text.Length > 0 && cur != prev)
            {
                prev = cur;
                idle = 0;
                lines++;
                Append(lines + ". (" + node + ") [" + who + "] " + text);
                if (text.Contains(EndText))
                {
                    reached = true;
                    Append("-- reached the last line of Ending after " + lines + " lines");
                    try { next.Invoke(runner, null); } catch (Exception) { }
                    yield return Wait(3);
                    Append("-- after the last line: running " + runner.IsDialogueRunning + " node " + CurrentNode(runner) + " scenes " + LoadedScenes());
                    break;
                }
            }
            else
            {
                idle++;
                if (idle == 25) { Append("-- stuck: no new line for 25 tries after " + lines + " lines, node " + CurrentNode(runner)); break; }
            }
            try { next.Invoke(runner, null); } catch (Exception e) { Append("RequestNextLine threw " + (e.InnerException ?? e).Message); }
        }
        Append("summary: nodes " + string.Join(" > ", visited) + " | lines " + lines + " | entered floor 2 or 3 " + entered23 + " | reached the end " + reached);
    }

    [UnityTest]
    [Timeout(1200000)]
    public IEnumerator Run()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
            Append("commit " + Head() + " begin " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        Application.logMessageReceived += OnLog;
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        yield return Wait(2);

        DialogueRunner runner = UnityEngine.Object.FindFirstObjectByType<DialogueRunner>();
        Append("runner=" + (runner != null) + " scene " + SceneManager.GetActiveScene().name + " running " + (runner != null && runner.IsDialogueRunning) + " node " + (runner != null ? CurrentNode(runner) : null));
        if (runner != null)
        {
            // 처음부터: 씬이 스스로 Start 를 돌리고 있으면 그대로 넘기고, 아니면 Start 에서 시작한다.
            yield return Walk(runner, runner.IsDialogueRunning ? null : "Start");
            string soFar = "";
            try { soFar = File.ReadAllText(Report); } catch (Exception) { }
            if (!soFar.Contains("-- reached the last line"))
            {
                Append("-- the walk from Start did not reach the end. going on from Floor1_After");
                runner = UnityEngine.Object.FindFirstObjectByType<DialogueRunner>();
                if (runner != null) yield return Walk(runner, "Floor1_After");
            }
        }
        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Append("end " + DateTime.Now.ToString("HH:mm:ss"));
        string all = File.ReadAllText(Report);
        Assert.IsFalse(all.Contains("!! 2층 또는 3층"), "2층 또는 3층으로 들어갔다");
        Assert.IsTrue(all.Contains("-- reached the last line"), "Ending 의 마지막 줄까지 가지 못했다");
    }
}
