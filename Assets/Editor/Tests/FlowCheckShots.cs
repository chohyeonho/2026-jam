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
    public IEnumerator StallTimes()
    {
        // order 289 temp check, branch tstall only, never merged.
        // call: unity-test <worktree> EditMode StallTimes TestName
        string rep = Folder + "멈춤_기록.txt";
        try { if (File.Exists(rep)) File.Delete(rep); } catch (Exception) { }
        Action<string> W = s => { try { File.AppendAllText(rep, s + "\n"); } catch (Exception) { } };
        W(Head() + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        Want = "풀어 주지";
        PlayerPrefs.DeleteKey(VnContinue.Key);
        PlayerPrefs.Save();
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.LogCallback onLog = (c, st, ty) => { if (ty != LogType.Log) W("   LOG " + ty + " at " + Time.unscaledTime.ToString("0.00") + ": " + c); };
        Application.logMessageReceived += onLog;
        yield return WaitFor(() => ShownMenu() != null, 15);
        yield return Wait(1);
        VnMainMenu menu = ShownMenu();
        UnityEngine.Object stage = null;
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (m != null && m.GetType().FullName == "BeforeJam.VN.VisualNovelStage") stage = m;
        W("menu shown=" + (menu != null) + " stage=" + (stage != null) + " runner=" + (Runner() != null) + " listener volume=" + AudioListener.volume + " paused=" + AudioListener.pause);
        if (menu == null || stage == null)
        {
            Application.logMessageReceived -= onLog;
            yield return new ExitPlayMode();
            Assert.Fail("no main menu or no stage");
        }
        object ss = Get(stage, "soundSettings");
        W("sound settings: " + (ss == null ? "(none)" : ss.ToString()));
        if (ss != null)
        {
            foreach (FieldInfo f in ss.GetType().GetFields(Any))
            {
                object v = f.GetValue(ss);
                if (v is IEnumerable en && !(v is string))
                {
                    foreach (object item in en)
                    {
                        if (item == null) continue;
                        string line = "   " + f.Name + ":";
                        if (item is AudioClip c0) line += " clip=" + (c0 != null ? c0.name + " " + c0.length.ToString("0.00") + "s" : "(null clip)");
                        else foreach (FieldInfo g in item.GetType().GetFields(Any))
                        {
                            object gv = g.GetValue(item);
                            line += " " + g.Name + "=" + (gv is AudioClip ac ? (ac != null ? ac.name + " " + ac.length.ToString("0.00") + "s" : "(null clip)")
                                : gv is UnityEngine.Object uo ? (uo != null ? uo.name : "(null)") : (gv ?? "(null)").ToString());
                        }
                        W(line);
                    }
                }
                else W("   " + f.Name + "=" + v);
            }
        }
        Func<string> audio = () =>
        {
            string s = "";
            foreach (AudioSource a in UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if (a == null) continue;
                if (!a.isPlaying && a.clip == null) continue;
                s += " [" + a.gameObject.name + " playing=" + a.isPlaying + " clip=" + (a.clip != null ? a.clip.name + " " + a.clip.length.ToString("0.00") + "s at " + a.time.ToString("0.00") : "(none, one-shot?)")
                    + " vol=" + a.volume.ToString("0.00") + " mute=" + a.mute + "]";
            }
            return s == "" ? " (no audio source playing or holding a clip)" : s;
        };

        menu.StartNew();
        TMP_Text lt = null, nt = null;
        double t0 = Time.unscaledTimeAsDouble;
        string last = null, lastDesc = "(new game pressed)", notes = "";
        double fullAt = -1, pressedAt = 0, repressAt = -1, lateAt = -1, offTime = 0;
        bool audioLogged = false, shotDone = false;
        int n = 0, gaps = 0, represses = 0;
        while (Time.unscaledTimeAsDouble - t0 < 800 && GameObject.Find("Ending Screen") == null)
        {
            yield return null;
            double t = Time.unscaledTimeAsDouble - t0;
            if (PuzzleFlow.IsRunning)
            {
                W("   minigame opened at " + t.ToString("0.00"));
                yield return WaitFor(() => UnityEngine.Object.FindFirstObjectByType<PlayerHealth>() != null, 20);
                yield return Wait(2.5);
                if (PuzzleFlow.IsRunning) PuzzleFlow.Finish(true);
                W("   minigame skipped as a success at " + (Time.unscaledTimeAsDouble - t0).ToString("0.00"));
                notes += " minigame";
                yield return Wait(1);
                continue;
            }
            bool opt = false;
            foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (m != null && m.GetType().Name == "OptionItem" && m.gameObject.activeInHierarchy) { opt = true; break; }
            if (opt)
            {
                yield return Wait(0.5);
                W("   options at " + t.ToString("0.00") + ": " + OptionTexts());
                Next();
                notes += " options";
                yield return Wait(0.5);
                continue;
            }
            if (lt == null)
            {
                foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (m == null) continue;
                    if (Get(m, "lineText") is TMP_Text tt) { lt = tt; nt = Get(m, "characterNameText") as TMP_Text; break; }
                }
                if (lt == null) continue;
            }
            float alpha = 1f;
            foreach (CanvasGroup g in lt.GetComponentsInParent<CanvasGroup>(true)) alpha *= g.alpha;
            bool boxOn = lt.gameObject.activeInHierarchy && alpha > 0.05f;
            string who = nt != null && nt.gameObject.activeInHierarchy ? nt.text : "";
            string text = lt.text ?? "";
            string key = who + "|" + text;
            string bgName = Get(stage, "CurrentBackground") as string;
            if (key != last && text.Length > 0 && boxOn)
            {
                n++;
                string desc = "[" + who + "] " + (text.Length > 20 ? text.Substring(0, 20) : text);
                double gap = t - pressedAt;
                if (gap > 1.0)
                {
                    gaps++;
                    W("   GAP " + gap.ToString("0.00") + "s (from the press to the next line) between <" + lastDesc + "> and <" + desc + ">, box off for " + offTime.ToString("0.00") + "s of it"
                        + (repressAt >= 0 ? ", pressed again at +2s (box was still on)" : "") + (lateAt >= 0 ? ", pressed again at +12s" : "") + (notes != "" ? ", in it:" + notes : ""));
                }
                W(n + " t=" + t.ToString("0.00") + " node=" + CurrentNode() + " bg=" + bgName + " box=" + boxOn + " " + desc);
                last = key; lastDesc = desc; fullAt = -1; pressedAt = -1; repressAt = -1; lateAt = -1; offTime = 0; audioLogged = false; notes = "";
                continue;
            }
            if (last == null)
            {
                continue;
            }
            if (fullAt < 0)
            {
                lt.ForceMeshUpdate();
                if (lt.maxVisibleCharacters >= lt.textInfo.characterCount) fullAt = t;
                continue;
            }
            if (pressedAt < 0)
            {
                if (t - fullAt >= 0.3) { Next(); pressedAt = t; }
                continue;
            }
            if (!boxOn) offTime += Time.unscaledDeltaTime;
            if (!audioLogged && !boxOn && t - pressedAt >= 0.6)
            {
                audioLogged = true;
                W("   box off 0.6s after the press at t=" + t.ToString("0.00") + " after <" + lastDesc + ">, audio:" + audio());
            }
            if (!shotDone && !boxOn && CurrentNode() == "Ending" && t - pressedAt >= 2.9)
            {
                shotDone = true;
                W("   shot at t=" + t.ToString("0.00") + " (" + (t - pressedAt).ToString("0.00") + "s after the press) bg=" + bgName + " audio:" + audio());
                yield return Shot("멈춤_hold.png");
                continue;
            }
            if (repressAt < 0 && boxOn && t - pressedAt >= 2.0)
            {
                represses++;
                repressAt = t;
                W("   PRESSED AGAIN at t=" + t.ToString("0.00") + ": 2s after one press the box still shows <" + lastDesc + ">");
                Next();
                continue;
            }
            if (lateAt < 0 && t - pressedAt >= 12.0)
            {
                represses++;
                lateAt = t;
                W("   PRESSED AGAIN at t=" + t.ToString("0.00") + ": 12s after one press no next line, box on=" + boxOn + " audio:" + audio());
                Next();
            }
        }
        double end = Time.unscaledTimeAsDouble - t0;
        W("end screen shown=" + (GameObject.Find("Ending Screen") != null) + " at t=" + end.ToString("0.00") + ", " + (pressedAt >= 0 ? (end - pressedAt).ToString("0.00") + "s after the last press" : "no press on the last line")
            + ", last line <" + lastDesc + ">, box off for " + offTime.ToString("0.00") + "s of it, node=" + CurrentNode() + " audio:" + audio());
        W("lines=" + n + " gaps over 1s=" + gaps + " pressed again=" + represses);
        yield return Wait(2);
        Want = null;
        PlayerPrefs.DeleteKey(VnContinue.Key);
        PlayerPrefs.Save();
        Application.logMessageReceived -= onLog;
        yield return new ExitPlayMode();
        W("done " + DateTime.Now.ToString("HH:mm:ss"));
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
