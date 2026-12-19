// 처음부터 대사를 넘기며 대본의 모든 길을 끝(엔딩 화면, 게임 오버 화면)까지 걷고,
// 화자가 있는 모든 대사 줄에서 화면의 초상이 그 줄 화자의 것이거나 없는지 본다.
// 화자는 무대와 따로, 이 시험이 러너에 붙인 SpeakerProbe 가 Yarn 이 건넨 줄에서 읽는다.
// 화면의 초상은 무대의 가운데 인물 그림(portrait)이 켜져 보이면 그 그림이고, 그 그림이 초상 목록에서 어느 인물의 것인지로 가른다.
// 걷는 법은 StallWalk 와 같다: VNMain.unity 를 열고 플레이 모드에 들어가 메인 메뉴를 StartNew(또는 이어하기)로 넘기고,
// 미니게임은 PuzzleFlow.Finish 로 건너뛴다. 길 목록도 StallWalk 의 것과 같다.
// call: unity-test <worktree> EditMode PortraitFollowsSpeaker TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BeforeJam.Flow;
using BeforeJam.VN;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Yarn.Unity;

public class PortraitFollowsSpeaker
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    const double GiveUpSeconds = 15;
    // 줄이 바뀐 뒤 초상이 자리를 잡기까지 기다리는 초(앞 인물이 흐려지며 내려가는 동안).
    const double SettleSeconds = 1.5;
    static string Report => Folder + "초상_화자_기록.txt";

    static readonly List<string> wrong = new List<string>();
    static readonly List<string> unfinished = new List<string>();
    static int checkedLines;

    /// <summary>러너에 붙어 Yarn 이 건네는 줄마다 화자 이름을 적는다. 무대의 코드와 따로 화자를 안다.</summary>
    public sealed class SpeakerProbe : DialoguePresenterBase
    {
        public static string Speaker;
        public static int Count;

        public override YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            Speaker = line.CharacterName;
            Count++;
            return YarnTask.CompletedTask;
        }
    }

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static double Now => EditorApplication.timeSinceStartup;

    static IEnumerator Wait(double seconds)
    {
        double t = Now;
        while (Now - t < seconds) yield return null;
    }

    static IEnumerator WaitFor(Func<bool> done, double max)
    {
        double began = Now;
        while (!done() && Now - began < max) yield return null;
    }

    static object Get(object o, string name)
    {
        if (o == null) return null;
        Type t = o.GetType();
        while (t != null)
        {
            FieldInfo f = t.GetField(name, Any | BindingFlags.DeclaredOnly);
            if (f != null) return f.GetValue(o);
            t = t.BaseType;
        }
        return null;
    }

    static DialogueRunner Runner() { return UnityEngine.Object.FindFirstObjectByType<DialogueRunner>(); }

    static global::BeforeJam.VN.VisualNovelStage Stage() { return UnityEngine.Object.FindFirstObjectByType<global::BeforeJam.VN.VisualNovelStage>(); }

    static TMP_Text Line()
    {
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (m == null) continue;
            if (Get(m, "lineText") is TMP_Text text) return text;
        }
        return null;
    }

    static bool WindowVisible(TMP_Text text)
    {
        if (text == null || !text.gameObject.activeInHierarchy) return false;
        float alpha = 1f;
        for (Transform t = text.transform; t != null; t = t.parent)
        {
            CanvasGroup group = t.GetComponent<CanvasGroup>();
            if (group != null) alpha *= group.alpha;
            Canvas canvas = t.GetComponent<Canvas>();
            if (canvas != null && !canvas.enabled) return false;
        }
        return alpha > 0.05f;
    }

    static List<MonoBehaviour> Options()
    {
        var list = new List<MonoBehaviour>();
        foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (m == null || m.GetType().Name != "OptionItem" || !m.gameObject.activeInHierarchy) continue;
            list.Add(m);
        }
        list.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
        return list;
    }

    static VnMainMenu ShownMenu()
    {
        foreach (VnMainMenu m in UnityEngine.Object.FindObjectsByType<VnMainMenu>(FindObjectsSortMode.None))
        {
            if (m != null && m.IsShown) return m;
        }
        return null;
    }

    static string Ended()
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        if (stage != null && Get(stage, "endScreen") is GameObject end && end != null && end.activeInHierarchy) return "엔딩";
        if (ShownMenu() != null) return null;
        foreach (Button b in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            if (b == null || !b.gameObject.activeInHierarchy) continue;
            TMP_Text label = b.GetComponentInChildren<TMP_Text>();
            if (label != null && label.text.Contains("메인화면으로")) return "게임오버";
        }
        return null;
    }

    static void Next()
    {
        DialogueRunner runner = Runner();
        if (runner == null) return;
        MethodInfo next = runner.GetType().GetMethod("RequestNextLine", Type.EmptyTypes);
        if (next != null) { try { next.Invoke(runner, null); } catch (Exception e) { Append("RequestNextLine 예외: " + e.Message); } }
    }

    /// <summary>화면에 보이는 가운데 인물 그림이 초상 목록에서 어느 인물의 것인지. 보이는 그림이 없으면 null, 목록에 없는 그림이면 "?".</summary>
    static string ShownWho()
    {
        global::BeforeJam.VN.VisualNovelStage stage = Stage();
        if (stage == null) return null;
        if (!(Get(stage, "portrait") is Image image) || image == null) return null;
        if (!image.enabled || image.sprite == null || image.color.a <= 0.01f || !image.gameObject.activeInHierarchy) return null;
        if (Get(stage, "portraits") is IList list)
        {
            foreach (object entry in list)
            {
                if (!(entry is global::BeforeJam.VN.VisualNovelStage.NamedSprite named)) continue;
                if (named.sprite != image.sprite || string.IsNullOrEmpty(named.name)) continue;
                int space = named.name.IndexOf(' ');
                return space < 0 ? named.name : named.name.Substring(0, space);
            }
        }
        return "?";
    }

    // 화자가 있는 줄이면, 초상이 자리를 잡을 때까지 기다린 뒤 그 줄 화자의 것이거나 없는지 본다.
    static IEnumerator CheckLine(string path, string shown, int countBefore)
    {
        yield return WaitFor(() => SpeakerProbe.Count != countBefore, 2);
        string speaker = SpeakerProbe.Speaker;
        if (string.IsNullOrEmpty(speaker))
        {
            Append("   지문: " + shown + " (초상=" + (ShownWho() ?? "없음") + ")");
            yield break;
        }
        string expected = global::BeforeJam.VN.VisualNovelStage.PortraitOf(speaker);
        Func<bool> right = () =>
        {
            string who = ShownWho();
            return who == null || who == expected;
        };
        yield return WaitFor(right, SettleSeconds);
        checkedLines++;
        string now = ShownWho();
        Append("   " + speaker + ": " + shown + " (초상=" + (now ?? "없음") + ", 화자의 초상=" + (expected ?? "없음") + ")");
        if (!right()) wrong.Add("길 " + path + ", 화자 " + speaker + " 줄 '" + shown + "' 에 초상 '" + now + "' 이 떠 있다(화자의 초상 '" + (expected ?? "없음") + "')");
    }

    static IEnumerator FreshScene()
    {
        AsyncOperation load = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        while (load != null && !load.isDone) yield return null;
        yield return WaitFor(() => ShownMenu() != null, 15);
        yield return Wait(1);
        DialogueRunner runner = Runner();
        if (runner != null && runner.GetComponent<SpeakerProbe>() == null)
        {
            SpeakerProbe probe = runner.gameObject.AddComponent<SpeakerProbe>();
            var presenters = new List<DialoguePresenterBase>(runner.DialoguePresenters) { probe };
            runner.DialoguePresenters = presenters;
        }
        SpeakerProbe.Speaker = null;
        SpeakerProbe.Count = 0;
    }

    static bool Continue(VnMainMenu menu)
    {
        foreach (MethodInfo m in typeof(VnMainMenu).GetMethods(Any))
        {
            if (m.GetParameters().Length != 0 || !m.Name.Contains("Continue") || m.ReturnType != typeof(void)) continue;
            try { m.Invoke(menu, null); return true; } catch (Exception e) { Append("   이어하기 예외: " + e.Message); }
        }
        return false;
    }

    static IEnumerator Walk(string name, int[] picks, bool clear, bool fromContinue)
    {
        Append("");
        Append("=== 길 " + name);
        yield return FreshScene();
        VnMainMenu menu = ShownMenu();
        if (Runner() == null || menu == null)
        {
            unfinished.Add(name + ": 러너나 메인 메뉴가 없다");
            yield break;
        }
        int countBefore = SpeakerProbe.Count;
        if (fromContinue)
        {
            if (!Continue(menu)) { unfinished.Add(name + ": 이어하기 메서드가 없다"); yield break; }
        }
        else menu.StartNew();
        yield return WaitFor(() => ShownMenu() == null, 5);
        yield return Wait(1.5);

        string last = null;
        int pickAt = 0;
        for (int step = 0; step < 400; step++)
        {
            if (PuzzleFlow.IsRunning)
            {
                yield return Wait(1.5);
                PuzzleFlow.Finish(clear);
                yield return Wait(1);
                last = null;
                continue;
            }
            string end = Ended();
            if (end != null)
            {
                Append("=== 길 " + name + " 끝까지 감: " + end);
                yield break;
            }
            TMP_Text text = Line();
            string shown = text == null ? "" : text.text;
            List<MonoBehaviour> options = Options();
            if (options.Count > 0)
            {
                int pick = pickAt < picks.Length ? picks[pickAt] : 0;
                pickAt++;
                yield return Wait(1.0);
                for (int tryPick = 0; tryPick < 8; tryPick++)
                {
                    List<MonoBehaviour> now = Options();
                    if (now.Count == 0) break;
                    MonoBehaviour item = now[Mathf.Clamp(pick, 0, now.Count - 1)];
                    if (tryPick % 2 == 0)
                    {
                        MethodInfo choose = item.GetType().GetMethod("InvokeOptionSelected", Any, null, Type.EmptyTypes, null);
                        if (choose != null) { try { choose.Invoke(item, null); } catch (Exception e) { Append("   선택 예외: " + e.Message); } }
                    }
                    else
                    {
                        var events = UnityEngine.EventSystems.EventSystem.current;
                        UnityEngine.EventSystems.ExecuteEvents.Execute(item.gameObject, new UnityEngine.EventSystems.PointerEventData(events), UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
                        UnityEngine.EventSystems.ExecuteEvents.Execute(item.gameObject, new UnityEngine.EventSystems.BaseEventData(events), UnityEngine.EventSystems.ExecuteEvents.submitHandler);
                    }
                    yield return Wait(0.6);
                }
            }
            else
            {
                if (shown != last && shown.Length > 0 && WindowVisible(text))
                {
                    last = shown;
                    yield return CheckLine(name, shown.Replace("\n", " "), countBefore);
                    countBefore = SpeakerProbe.Count;
                }
                Next();
            }

            double sent = Now;
            double lastPress = Now;
            bool came = false;
            while (Now - sent < GiveUpSeconds)
            {
                yield return null;
                TMP_Text t = Line();
                string now = t == null ? "" : t.text;
                if (PuzzleFlow.IsRunning || Ended() != null) came = true;
                else if (Options().Count > 0 && options.Count == 0) came = true;
                else if (now != shown && now.Length > 0 && WindowVisible(t)) came = true;
                if (came) break;
                if (Now - lastPress >= 0.5)
                {
                    lastPress = Now;
                    if (Options().Count == 0) Next();
                }
            }
            if (!came)
            {
                unfinished.Add(name + ": 줄 '" + shown + "' 뒤 넘어가지 않음");
                yield break;
            }
        }
        unfinished.Add(name + ": 400 걸음 안에 끝나지 않음");
    }

    [UnityTest]
    [Timeout(1500000)]
    public IEnumerator PortraitIsSpeakersOnEveryLine()
    {
        wrong.Clear();
        unfinished.Clear();
        checkedLines = 0;
        try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
        Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " PortraitFollowsSpeaker");
        PlayerPrefs.DeleteKey(VnContinue.Key);
        PlayerPrefs.Save();
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;

        yield return Walk("1 바로 갈게요, 리본 풀어 줌", new[] { 0, 0 }, true, false);
        yield return Walk("2 바로 갈게요, 리본 안 풀어 줌", new[] { 0, 1 }, true, false);
        yield return Walk("3 시급 올려 주면, 리본 풀어 줌", new[] { 1, 0 }, true, false);
        yield return Walk("4 시급 올려 주면, 리본 안 풀어 줌", new[] { 1, 1 }, true, false);
        yield return Walk("5 엔딩 뒤 이어하기, 리본 풀어 줌", new[] { 0 }, true, true);
        yield return Walk("6 엔딩 뒤 이어하기, 리본 안 풀어 줌", new[] { 1 }, true, true);
        yield return Walk("7 미니게임 실패", new[] { 0 }, false, false);
        yield return Walk("8 게임 오버 뒤 이어하기, 리본 안 풀어 줌", new[] { 1 }, true, true);

        Append("");
        Append("본 줄 " + checkedLines + "개, 어긋난 줄 " + wrong.Count + "개, 끝까지 못 간 길 " + unfinished.Count + "개");
        foreach (string w in wrong) Append("  " + w);
        foreach (string u in unfinished) Append("  " + u);
        yield return new ExitPlayMode();
        Assert.Greater(checkedLines, 0, "화자가 있는 줄을 하나도 보지 못했다");
        Assert.IsEmpty(wrong, string.Join("\n", wrong));
        Assert.IsEmpty(unfinished, string.Join("\n", unfinished));
    }
}
