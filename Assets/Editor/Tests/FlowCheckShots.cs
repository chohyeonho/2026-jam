// order 289 temp check, branch tgameover only, never merged.
// Follows Assets/Editor/Tests/ContinueRun.cs (origin/tcontinue ca61890) and StorefrontShots.cs (origin/tstorefront 995ce65) of this repository.
// call: unity-test <worktree> EditMode FlowCheckShots TestName
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using BeforeJam.Core;
using BeforeJam.Flow;
using BeforeJam.HairyBall;
using BeforeJam.VN;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Yarn.Unity;

public class FlowCheckShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static string Report => Folder + "리본_흐름_기록.txt";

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
        string c = condition ?? "";
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert
            || c.Contains("Error") || c.Contains("Exception") || c.Contains("undefined node") || c.Contains("YS"))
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

    static DialogueRunner Runner() { return UnityEngine.Object.FindFirstObjectByType<DialogueRunner>(); }
    static VisualNovelStage Stage() { return UnityEngine.Object.FindFirstObjectByType<VisualNovelStage>(); }

    static string CurrentNode()
    {
        return Get(Get(Runner(), "Dialogue"), "CurrentNode") as string;
    }

    static string LineText()
    {
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (m == null) continue;
            if (Get(m, "lineText") is TMP_Text text)
            {
                string who = (Get(m, "characterNameText") as TMP_Text)?.text;
                return (string.IsNullOrEmpty(who) ? "" : who + ": ") + text.text;
            }
        }
        return "(no line presenter)";
    }

    static VnMainMenu ShownMenu()
    {
        foreach (VnMainMenu m in UnityEngine.Object.FindObjectsByType<VnMainMenu>(FindObjectsSortMode.None))
        {
            if (m != null && m.IsShown) return m;
        }
        return null;
    }

    static Button FindButton(string name)
    {
        foreach (Button b in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            if (b != null && b.gameObject.name == name) return b;
        }
        return null;
    }

    static bool GameOverShown()
    {
        object v = Get(Stage(), "IsGameOverShown");
        return v is bool b && b;
    }

    static void Next()
    {
        DialogueRunner runner = Runner();
        if (runner == null) return;
        // options: the first one
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (m == null || m.GetType().Name != "OptionItem" || !m.gameObject.activeInHierarchy) continue;
            if (Want != null && OptionTexts().Contains(Want) && !OptionText(m).Contains(Want)) continue;
            Append("   option to pick: " + OptionText(m) + " (all: " + OptionTexts() + ")");
            MethodInfo pick = m.GetType().GetMethod("InvokeOptionSelected", Any, null, Type.EmptyTypes, null);
            if (pick != null) { try { pick.Invoke(m, null); Append("   option picked (first)"); } catch (Exception) { } }
            return;
        }
        MethodInfo next = runner.GetType().GetMethod("RequestNextLine", Type.EmptyTypes);
        if (next != null) { try { next.Invoke(runner, null); } catch (Exception) { } }
    }

    static IEnumerator AdvanceUntil(Func<bool> done, double max, string label)
    {
        int lines = 0;
        string last = LineText();
        double began = EditorApplication.timeSinceStartup;
        bool ok = false;
        while (EditorApplication.timeSinceStartup - began < max)
        {
            yield return Wait(0.4);
            if (done()) { ok = true; break; }
            string now = LineText();
            if (now != last) { last = now; lines++; }
            Next();
        }
        Append(label + ": reached=" + ok + " line changes=" + lines + " last line=" + last + " node=" + CurrentNode()
            + " seconds=" + (EditorApplication.timeSinceStartup - began).ToString("0.0"));
    }

    static IEnumerator WaitFor(Func<bool> done, double max)
    {
        double began = EditorApplication.timeSinceStartup;
        while (!done() && EditorApplication.timeSinceStartup - began < max) yield return null;
    }

    static IEnumerator Shot(string file)
    {
        string shot = Folder + file;
        try { if (File.Exists(shot)) File.Delete(shot); } catch (Exception) { }
        ScreenCapture.CaptureScreenshot(shot);
        for (int w = 0; w < 300 && !File.Exists(shot); w++) yield return null;
        Append("   shot " + file + " exists " + File.Exists(shot));
    }

    static string BackgroundInfo()
    {
        VisualNovelStage stage = Stage();
        Image bg = Get(stage, "background") as Image;
        string rect = "";
        if (bg != null)
        {
            var c = new Vector3[4];
            bg.rectTransform.GetWorldCorners(c);
            rect = "corners(px) x " + c[0].x.ToString("0.0") + ".." + c[2].x.ToString("0.0") + " y " + c[0].y.ToString("0.0") + ".." + c[2].y.ToString("0.0");
        }
        return "background name=" + (stage != null ? stage.CurrentBackground : "")
            + " sprite=" + (bg != null && bg.sprite != null ? bg.sprite.name + " " + bg.sprite.rect.width + "x" + bg.sprite.rect.height : "(none)")
            + " preserveAspect=" + (bg != null && bg.preserveAspect) + " " + rect + " screen=" + Screen.width + "x" + Screen.height;
    }

    static string MinigameState()
    {
        PlayerHealth player = UnityEngine.Object.FindFirstObjectByType<PlayerHealth>();
        string s = "puzzle running=" + PuzzleFlow.IsRunning + " number=" + PuzzleFlow.Number
            + " time left=" + (player != null ? player.Health.ToString("0.00") : "(no PlayerHealth)");
        int found = 0;
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (m == null || found >= 10) continue;
            Type t = m.GetType();
            if (t.Namespace == null || !t.Namespace.StartsWith("BeforeJam")) continue;
            foreach (PropertyInfo p in t.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            {
                if (!(p.Name.Contains("Progress") || p.Name.Contains("Percent"))) continue;
                if (p.PropertyType != typeof(float) && p.PropertyType != typeof(int)) continue;
                if (p.GetIndexParameters().Length > 0) continue;
                try { s += " " + t.Name + "." + p.Name + "=" + p.GetValue(m); found++; } catch (Exception) { }
            }
        }
        return s;
    }

    static string Scenes()
    {
        string s = "";
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            s += (i > 0 ? "," : "") + UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).name;
        return s;
    }

    // order 290 temp check, branch tribbon only, never merged.
    // call: unity-test <worktree> EditMode RibbonBothPaths TestName
    static string Want;

    static string OptionText(MonoBehaviour m)
    {
        TMP_Text t = m != null ? m.GetComponentInChildren<TMP_Text>(true) : null;
        return t != null ? t.text : "";
    }

    static string OptionTexts()
    {
        string s = "";
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (m == null || m.GetType().Name != "OptionItem" || !m.gameObject.activeInHierarchy) continue;
            s += "[" + OptionText(m) + "]";
        }
        return s;
    }

    static bool RibbonOptionsShown()
    {
        return CurrentNode() == "RibbonChoice" && OptionTexts().Contains("풀어 주지");
    }

    [UnityTest]
    [Timeout(900000)]
    public IEnumerator RibbonBothPaths()
    {
        try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
        Append(Head() + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        Want = null;
        PlayerPrefs.DeleteKey(VnContinue.Key);
        PlayerPrefs.Save();
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        yield return WaitFor(() => ShownMenu() != null, 15);
        yield return Wait(1);
        DialogueRunner runner = Runner();
        VnMainMenu menu = ShownMenu();
        Append("1 first open: runner=" + (runner != null) + " stage=" + (Stage() != null) + " menu shown=" + (menu != null));
        if (runner == null || menu == null)
        {
            Append("STOP: no runner or no main menu");
            Application.logMessageReceived -= OnLog;
            yield return new ExitPlayMode();
            Assert.Fail("no runner or no main menu");
        }

        // 2. new game, to the trapped line in Floor1
        menu.StartNew();
        yield return Wait(4);
        Append("2 new game: node=" + CurrentNode() + " first line=" + LineText());
        yield return AdvanceUntil(() => LineText().Contains("여긴 어디지"), 200, "2 lines to the trapped line");
        yield return Wait(2);
        Append("2 trapped line: node=" + CurrentNode() + " line=" + LineText() + " background=" + (Stage() != null ? Stage().CurrentBackground : ""));
        yield return Shot("갇힘_대사.png");

        // 3. minigame, skipped as a success
        yield return AdvanceUntil(() => PuzzleFlow.IsRunning, 200, "3 lines to the minigame");
        yield return WaitFor(() => UnityEngine.Object.FindFirstObjectByType<PlayerHealth>() != null, 20);
        yield return Wait(2.5);
        Append("3 minigame open: puzzle running=" + PuzzleFlow.IsRunning);
        if (PuzzleFlow.IsRunning) { PuzzleFlow.Finish(true); Append("3 PuzzleFlow.Finish(true)"); }
        yield return Wait(1);

        // 4. the ribbon choice
        yield return AdvanceUntil(RibbonOptionsShown, 200, "4 lines to the ribbon options");
        yield return Wait(1.5);
        Append("4 ribbon options: node=" + CurrentNode() + " options=" + OptionTexts() + " last line=" + LineText()
            + " background=" + (Stage() != null ? Stage().CurrentBackground : ""));
        yield return Shot("리본_선택지.png");

        // 5. path one: release
        Want = "풀어 준다";
        Next();
        yield return AdvanceUntil(() => LineText().Contains("출근 안 해도") || GameObject.Find("Ending Screen") != null, 60, "5 release: lines to the last line");
        yield return Wait(1);
        Append("5 release last line: node=" + CurrentNode() + " line=" + LineText());
        Append("5 release " + BackgroundInfo());
        yield return AdvanceUntil(() => GameObject.Find("Ending Screen") != null, 60, "5 release: lines to the end screen");
        yield return Wait(3.5);
        Append("5 release end screen: shown=" + (GameObject.Find("Ending Screen") != null) + " saved=" + PlayerPrefs.GetInt(VnContinue.Key, 0));
        yield return Shot("리본_풀어줌_끝.png");

        // 6. back to the main menu by hand, then continue: must land right before the ribbon options
        Append("6 by hand: VnContinue.Save(EndingSeen) and ScreenFade.LoadScene(VNMain) (the end screen's own input is not pressed here)");
        VnContinue.Save(VnContinue.EndingSeen);
        ScreenFade.LoadScene("VNMain");
        yield return Wait(1);
        yield return WaitFor(() => ShownMenu() != null && GameObject.Find("Ending Screen") == null, 20);
        yield return Wait(2);
        menu = ShownMenu();
        Button cont = FindButton("이어하기");
        Append("6 main menu: shown=" + (menu != null) + " can continue=" + (menu != null && menu.CanContinue)
            + " interactable=" + (cont != null && cont.interactable) + " saved=" + PlayerPrefs.GetInt(VnContinue.Key, 0));
        if (cont != null && cont.interactable && menu != null)
        {
            cont.onClick.Invoke();
            yield return Wait(0.3);
            Append("6 continue pressed: started node=" + menu.StartedNode);
            yield return Wait(3.5);
            Append("6 node=" + CurrentNode() + " first line=" + LineText() + " background=" + (Stage() != null ? Stage().CurrentBackground : ""));

            // 7. path two: do not release, the old Ending node to its end screen
            Want = "풀어 주지";
            yield return AdvanceUntil(RibbonOptionsShown, 60, "7 lines to the ribbon options again");
            yield return Wait(1);
            Append("7 ribbon options again: node=" + CurrentNode() + " options=" + OptionTexts());
            Next();
            yield return AdvanceUntil(() => CurrentNode() == "Ending" || GameObject.Find("Ending Screen") != null, 60, "7 keep: lines to node Ending");
            yield return Wait(3.5);
            Append("7 keep: node=" + CurrentNode() + " first line=" + LineText() + " background=" + (Stage() != null ? Stage().CurrentBackground : ""));
            yield return AdvanceUntil(() => GameObject.Find("Ending Screen") != null, 240, "7 keep: lines to the end screen");
            yield return Wait(3.5);
            Append("7 keep end screen: shown=" + (GameObject.Find("Ending Screen") != null) + " saved=" + PlayerPrefs.GetInt(VnContinue.Key, 0));
        }
        else Append("6 SKIPPED: continue cannot be pressed");

        Want = null;
        PlayerPrefs.DeleteKey(VnContinue.Key);
        PlayerPrefs.Save();
        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
        Append("done, saved value cleared " + DateTime.Now.ToString("HH:mm:ss"));
    }

    // order 289 temp check, branch tstall2 only, never merged.
    // call: unity-test <worktree> EditMode RingbackLine TestName
    static string RingReport => Folder + "연결음_흐름_기록.txt";

    static void RAppend(string line)
    {
        try { File.AppendAllText(RingReport, line + "\n"); } catch (Exception) { }
    }

    static void OnRingLog(string condition, string stack, LogType type)
    {
        string c = condition ?? "";
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert
            || c.Contains("Error") || c.Contains("Exception") || c.Contains("undefined node") || c.Contains("YS"))
            RAppend("LOG " + type + ": " + condition);
    }

    static BeforeJam.VN.VisualNovelStage RingStage() { return UnityEngine.Object.FindFirstObjectByType<BeforeJam.VN.VisualNovelStage>(); }
    static bool EndShown() { return GameObject.Find("Ending Screen") != null; }
    static bool IsRingback(string line) { return line != null && line.Contains("뚜르르"); }

    static string SfxState()
    {
        BeforeJam.VN.VisualNovelStage stage = RingStage();
        return "SfxPlaying=" + SoundManager.SfxPlaying + " AutoAdvanceWaiting=" + (stage != null && stage.AutoAdvanceWaiting);
    }

    static void PickWant()
    {
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (m == null || m.GetType().Name != "OptionItem" || !m.gameObject.activeInHierarchy) continue;
            if (Want != null && !OptionText(m).Contains(Want)) continue;
            MethodInfo pick = m.GetType().GetMethod("InvokeOptionSelected", Any, null, Type.EmptyTypes, null);
            if (pick != null) { try { pick.Invoke(m, null); } catch (Exception) { } }
            RAppend("   option picked: " + OptionText(m));
            return;
        }
    }

    static void PressLine()
    {
        DialogueRunner runner = Runner();
        if (runner != null) runner.RequestNextLine();
    }

    static int RingSeen;
    static int RingLeft;
    static int RingStalls;

    // From the ribbon choice to the end screen, every line logged with the time it shows.
    // press: the ringback line is pressed 0.3 s after it shows, and again every 0.3 s until the line changes; else it is waited on.
    static IEnumerator RunEnding(bool press, string label, bool shoot)
    {
        RingSeen = 0; RingLeft = 0; RingStalls = 0;
        double t0 = Time.realtimeSinceStartup;
        string last = LineText();
        double ringAt = -1;
        int presses = 0;
        bool shot = false;
        double nextPress = t0 + 0.4;
        double checkAt = -1;
        RAppend(label + " 0.00s node=" + CurrentNode() + " line=" + last);
        while (!EndShown() && Time.realtimeSinceStartup - t0 < 300)
        {
            yield return null;
            double t = Time.realtimeSinceStartup;
            string ts = (t - t0).ToString("0.00") + "s";
            string now = LineText();
            if (checkAt > 0 && t >= checkAt)
            {
                checkAt = -1;
                RAppend(label + "   0.3s after leaving the ringback line: " + SfxState() + " line=" + now);
            }
            if (now != last)
            {
                bool wasRing = IsRingback(last);
                string extra = wasRing ? "   <- left the ringback line after " + (t - ringAt).ToString("0.00") + "s, presses=" + presses + ", " + SfxState() : "";
                RAppend(label + " " + ts + " node=" + CurrentNode() + " line=" + now + extra);
                if (wasRing) { RingLeft++; checkAt = t + 0.3; }
                last = now;
                nextPress = t + 0.4;
                if (IsRingback(now))
                {
                    RingSeen++;
                    ringAt = t;
                    presses = 0;
                    BeforeJam.VN.VisualNovelStage stage = RingStage();
                    AudioClip clip = stage != null ? stage.SoundClip("ringback") : null;
                    RAppend(label + "   ringback line " + RingSeen + " shows: " + SfxState()
                        + " clip=" + (clip != null ? clip.name + " " + clip.length.ToString("0.00") + "s" : "(none)"));
                    nextPress = press ? t + 0.3 : double.MaxValue;
                }
                continue;
            }
            if (IsRingback(now))
            {
                if (!press && shoot && !shot && t - ringAt >= 1.0)
                {
                    shot = true;
                    yield return Shot("연결음_줄.png");
                    RAppend(label + "   shot 연결음_줄.png at " + (Time.realtimeSinceStartup - ringAt).ToString("0.00") + "s on the line, exists=" + File.Exists(Folder + "연결음_줄.png") + " line still=" + LineText());
                    continue;
                }
                if (!press && t - ringAt > 12)
                {
                    RingStalls++;
                    RAppend(label + "   STALL: the ringback line did not move by itself in 12s, " + SfxState() + "; pressing to go on");
                    PressLine();
                    ringAt = t;
                    continue;
                }
                if (t >= nextPress)
                {
                    presses++;
                    string before = SfxState();
                    PressLine();
                    RAppend(label + "   press " + presses + " at " + (t - ringAt).ToString("0.00") + "s on the ringback line, before: " + before);
                    nextPress = t + 0.3;
                }
                continue;
            }
            if (t >= nextPress)
            {
                nextPress = t + 0.4;
                if (OptionTexts().Length > 0) PickWant(); else PressLine();
            }
        }
        RAppend(label + " end: end screen=" + EndShown() + " ringback lines=" + RingSeen + " left=" + RingLeft + " stalls=" + RingStalls
            + " seconds=" + (Time.realtimeSinceStartup - t0).ToString("0.0"));
    }

    [UnityTest]
    [Timeout(900000)]
    public IEnumerator RingbackLine()
    {
        try { if (File.Exists(RingReport)) File.Delete(RingReport); } catch (Exception) { }
        RAppend(Head() + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        Want = null;
        VnContinue.Save(VnContinue.EndingSeen);
        PlayerPrefs.Save();
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived -= OnRingLog;
        Application.logMessageReceived += OnRingLog;
        string fail = "";
        for (int pass = 0; pass < 2; pass++)
        {
            bool press = pass == 0;
            string label = press ? "(가) press" : "(나) wait";
            if (pass == 1)
            {
                VnContinue.Save(VnContinue.EndingSeen);
                ScreenFade.LoadScene("VNMain");
                yield return Wait(1);
                yield return WaitFor(() => ShownMenu() != null && !EndShown(), 20);
            }
            else yield return WaitFor(() => ShownMenu() != null, 15);
            yield return Wait(2);
            VnMainMenu menu = ShownMenu();
            Button cont = FindButton("이어하기");
            RAppend(label + " main menu: shown=" + (menu != null) + " can continue=" + (menu != null && menu.CanContinue)
                + " stage=" + (RingStage() != null) + " runner=" + (Runner() != null));
            if (menu == null || cont == null || !cont.interactable) { fail += label + " continue cannot be pressed; "; RAppend(label + " STOP: continue cannot be pressed"); break; }
            cont.onClick.Invoke();
            yield return Wait(3.5);
            RAppend(label + " continued: node=" + CurrentNode() + " line=" + LineText());
            Want = "풀어 주지";
            double b = EditorApplication.timeSinceStartup;
            while (!RibbonOptionsShown() && EditorApplication.timeSinceStartup - b < 60)
            {
                yield return Wait(0.4);
                if (!RibbonOptionsShown()) PressLine();
            }
            yield return Wait(1);
            RAppend(label + " ribbon options: " + OptionTexts());
            if (!RibbonOptionsShown()) { fail += label + " no ribbon options; "; break; }
            PickWant();
            yield return RunEnding(press, label, !press);
            yield return Wait(3.5);
            RAppend(label + " end screen shown=" + EndShown());
            if (!EndShown()) fail += label + " no end screen; ";
            if (RingSeen != 2) fail += label + " ringback lines " + RingSeen + "; ";
            if (RingStalls > 0) fail += label + " stalls " + RingStalls + "; ";
        }
        Want = null;
        PlayerPrefs.DeleteKey(VnContinue.Key);
        PlayerPrefs.Save();
        Application.logMessageReceived -= OnRingLog;
        yield return new ExitPlayMode();
        RAppend("done " + DateTime.Now.ToString("HH:mm:ss") + " fail=" + fail);
        Assert.IsEmpty(fail);
    }

    [UnityTest]
    [Timeout(900000)]
    public IEnumerator FailThenContinue_ThenClearThenContinue()
    {
        try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
        Append(Head() + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        PlayerPrefs.DeleteKey(VnContinue.Key);
        PlayerPrefs.Save();
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        yield return WaitFor(() => ShownMenu() != null, 15);
        yield return Wait(1);

        // 1. main menu
        DialogueRunner runner = Runner();
        VnMainMenu menu = ShownMenu();
        Append("1 first open: scenes=" + Scenes() + " runner=" + (runner != null) + " autoStart=" + (runner != null && runner.autoStart)
            + " dialogue running=" + (runner != null && runner.IsDialogueRunning) + " stage=" + (Stage() != null)
            + " menu components=" + UnityEngine.Object.FindObjectsByType<VnMainMenu>(FindObjectsSortMode.None).Length
            + " menu shown=" + (menu != null) + " can continue=" + (menu != null && menu.CanContinue) + " saved=" + PlayerPrefs.GetInt(VnContinue.Key, 0));
        if (menu == null && runner != null && Stage() != null && !runner.IsDialogueRunning)
        {
            Append("FALLBACK: no main menu came by itself; adding VnMainMenu to the stage by hand");
            menu = Stage().gameObject.AddComponent<VnMainMenu>();
            menu.Init(runner);
            yield return Wait(1);
        }
        if (runner == null || menu == null)
        {
            Append("STOP: no runner or no main menu");
            Application.logMessageReceived -= OnLog;
            yield return new ExitPlayMode();
            Assert.Fail("no runner or no main menu");
        }
        yield return Shot("흐름확인_메인화면.png");

        // 2. new game, opening
        menu.StartNew();
        yield return Wait(4);
        Append("2 new game: started node=" + menu.StartedNode + " node=" + CurrentNode() + " first line=" + LineText());
        Append("2 opening " + BackgroundInfo());
        yield return Shot("바깥배경_오프닝.png");

        // 3. to the minigame
        yield return AdvanceUntil(() => PuzzleFlow.IsRunning, 200, "3 lines to the minigame");
        yield return WaitFor(() => UnityEngine.Object.FindFirstObjectByType<PlayerHealth>() != null, 20);
        yield return Wait(2.5);
        Append("3 minigame open: scenes=" + Scenes() + " saved=" + PlayerPrefs.GetInt(VnContinue.Key, 0) + " " + MinigameState());

        // 4. fail by time
        PlayerHealth player = UnityEngine.Object.FindFirstObjectByType<PlayerHealth>();
        if (player != null)
        {
            player.Step(59f, true, false);
            player.Step(1f, true, false);
            player.Step(5f, true, false);
            Append("4 sixty seconds put in: time left=" + player.Health.ToString("0.00") + " failed=" + player.HasFailed + " puzzle running=" + PuzzleFlow.IsRunning);
        }
        yield return Wait(1);
        if (PuzzleFlow.IsRunning)
        {
            Append("FALLBACK: the time did not end the puzzle; PuzzleFlow.Finish(false) by hand");
            PuzzleFlow.Finish(false);
        }
        yield return AdvanceUntil(() => GameOverShown() || FindButton("메인화면으로") != null, 90, "4 fail lines to the game over screen");
        yield return Wait(2);
        Append("4 game over: IsGameOverShown=" + GameOverShown() + " button=" + (FindButton("메인화면으로") != null)
            + " saved=" + PlayerPrefs.GetInt(VnContinue.Key, 0) + " scenes=" + Scenes());
        yield return Shot("게임오버_화면.png");

        // 5. back to the main menu
        Button leave = FindButton("메인화면으로");
        if (leave != null) { leave.onClick.Invoke(); Append("5 pressed the button 메인화면으로"); }
        else
        {
            VisualNovelStage st = Stage();
            MethodInfo lg = st != null ? st.GetType().GetMethod("LeaveGameOver", Any, null, Type.EmptyTypes, null) : null;
            Append("5 no button found; LeaveGameOver by reflection found=" + (lg != null));
            if (lg != null) { try { lg.Invoke(st, null); } catch (Exception e) { Append("   " + e.Message); } }
        }
        yield return Wait(1);
        yield return WaitFor(() => ShownMenu() != null && !GameOverShown(), 25);
        yield return Wait(2);
        menu = ShownMenu();
        Button cont = FindButton("이어하기");
        Append("5 main menu back: menu shown=" + (menu != null) + " can continue=" + (menu != null && menu.CanContinue)
            + " button found=" + (cont != null) + " interactable=" + (cont != null && cont.interactable)
            + " saved=" + PlayerPrefs.GetInt(VnContinue.Key, 0) + " scenes=" + Scenes() + " puzzle running=" + PuzzleFlow.IsRunning);
        yield return Shot("게임오버_메인화면.png");

        // 6. continue: before the minigame
        if (cont != null && cont.interactable && menu != null)
        {
            cont.onClick.Invoke();
            yield return Wait(0.3);
            Append("6 continue pressed: started node=" + menu.StartedNode);
            yield return Wait(3);
            Append("6 node=" + CurrentNode() + " first line=" + LineText() + " background=" + (Stage() != null ? Stage().CurrentBackground : ""));
            yield return AdvanceUntil(() => PuzzleFlow.IsRunning, 200, "6 lines to the minigame again");
            yield return WaitFor(() => UnityEngine.Object.FindFirstObjectByType<PlayerHealth>() != null, 20);
            yield return Wait(2.5);
            Append("6 minigame again: scenes=" + Scenes() + " saved=" + PlayerPrefs.GetInt(VnContinue.Key, 0) + " " + MinigameState());
        }
        else Append("6 SKIPPED: continue cannot be pressed");

        // 7. success side
        if (PuzzleFlow.IsRunning)
        {
            PuzzleFlow.Finish(true);
            Append("7 PuzzleFlow.Finish(true)");
            yield return Wait(1);
            yield return AdvanceUntil(() => CurrentNode() == "Ending" || GameObject.Find("Ending Screen") != null, 200, "7 lines to node Ending");
            yield return Wait(3.5);
            Append("7 ending: node=" + CurrentNode() + " first line=" + LineText() + " saved=" + PlayerPrefs.GetInt(VnContinue.Key, 0));
            Append("7 ending " + BackgroundInfo());
            yield return Shot("바깥배경_엔딩.png");
            yield return AdvanceUntil(() => GameObject.Find("Ending Screen") != null, 200, "7 lines to the end screen");
            Append("7 saved while end screen is up=" + PlayerPrefs.GetInt(VnContinue.Key, 0));

            yield return Wait(1.5);
            VnMainMenu old = ShownMenu();
            Keyboard keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            bool back = false;
            for (int i = 0; i < 20 && !back; i++)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return Wait(0.5);
                back = ShownMenu() != null && GameObject.Find("Ending Screen") == null;
            }
            Append("8 space on end screen brought the main menu back=" + back);
            if (!back)
            {
                Append("FALLBACK: the queued Space did not reach the end screen in the check editor; saving and loading scene VNMain by hand");
                VnContinue.Save(VnContinue.EndingSeen);
                ScreenFade.LoadScene("VNMain");
                yield return Wait(1);
                yield return WaitFor(() => ShownMenu() != null && GameObject.Find("Ending Screen") == null, 20);
            }
            yield return Wait(2);
            menu = ShownMenu();
            cont = FindButton("이어하기");
            Append("8 after ending: menu shown=" + (menu != null) + " can continue=" + (menu != null && menu.CanContinue)
                + " interactable=" + (cont != null && cont.interactable) + " saved=" + PlayerPrefs.GetInt(VnContinue.Key, 0));
            if (cont != null && cont.interactable && menu != null)
            {
                cont.onClick.Invoke();
                yield return Wait(0.3);
                Append("8 continue pressed: started node=" + menu.StartedNode);
                yield return Wait(3.5);
                Append("8 node=" + CurrentNode() + " first line=" + LineText() + " background=" + (Stage() != null ? Stage().CurrentBackground : "")
                    + " puzzle running=" + PuzzleFlow.IsRunning);
            }
        }
        else Append("7 SKIPPED: the minigame is not open");

        PlayerPrefs.DeleteKey(VnContinue.Key);
        PlayerPrefs.Save();
        Application.logMessageReceived -= OnLog;
        yield return new ExitPlayMode();
        Append("done, saved value cleared " + DateTime.Now.ToString("HH:mm:ss"));
    }
}
