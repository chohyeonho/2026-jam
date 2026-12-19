// 선택지는 마우스 포인터를 받지 않고 키보드로만 고른다(현호님 12-19 09:38, 마우스가 선택지 밖으로 나가자 고른 표시가 사라져 두 선택지가 다 회색이던 일).
// 처음부터 실제 Space 누름으로 대사를 넘겨 첫 선택 창까지 가서, 첫 선택지가 골라져 있는지 보고,
// 실제 마우스 포인터를 다른 선택지 위로, 창 밖으로 옮기고 그 선택지와 빈 곳을 왼쪽 클릭해도 고른 칸이 그대로이고 창이 닫히지 않는지 본다.
// 그 뒤 아래 화살표로 둘째 선택지로 옮기고 Enter 로 정하면, 그 갈래의 첫 대사 줄(VNMain.yarn 에서 그 선택지 줄 아래로 들여쓴 첫 대사 줄)이
// 넘기지 않은 채 대사 창에 보이는지 본다(정한 Enter 가 그 줄까지 넘기면 실패다).
// 입력은 NoUntieRealPlay 처럼 Input System 설정의 사본을 걸고 실제 장치 입력으로 넣는다. 미니게임이 열리면 PuzzleFlow.Finish(true)로 넘긴다.
// call: unity-test <worktree> EditMode OptionsKeyboardOnly TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using BeforeJam.Flow;
using BeforeJam.VN;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Yarn.Unity;

public class OptionsKeyboardOnly
{
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    const string YarnPath = "Assets/Dialogue/VNMain.yarn";
    const double FirstLineWait = 6;

    static Mouse mouse;
    static Keyboard keyboard;
    static InputSettings savedSettings;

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

    static VnMainMenu ShownMenu()
    {
        foreach (VnMainMenu m in UnityEngine.Object.FindObjectsByType<VnMainMenu>(FindObjectsSortMode.None))
            if (m != null && m.IsShown) return m;
        return null;
    }

    static List<OptionItem> Options()
    {
        var list = new List<OptionItem>();
        foreach (OptionItem m in UnityEngine.Object.FindObjectsByType<OptionItem>(FindObjectsSortMode.None))
            if (m != null && m.gameObject.activeInHierarchy) list.Add(m);
        list.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
        return list;
    }

    static string OptionText(OptionItem option)
    {
        TMP_Text text = option == null ? null : option.GetComponentInChildren<TMP_Text>(true);
        return text == null ? "" : text.text;
    }

    static GameObject Selected() => EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;

    static string Name(GameObject go) => go == null ? "(없음)" : go.name + " '" + (go.GetComponent<OptionItem>() is OptionItem o ? OptionText(o) : "") + "'";

    static Vector2 ScreenPos(RectTransform r)
    {
        Canvas c = r.GetComponentInParent<Canvas>();
        Camera cam = null;
        if (c != null)
        {
            c = c.rootCanvas;
            if (c.renderMode != RenderMode.ScreenSpaceOverlay) cam = c.worldCamera;
        }
        return RectTransformUtility.WorldToScreenPoint(cam, r.TransformPoint(r.rect.center));
    }

    static IEnumerator PressKey(Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
        yield return null;
    }

    static IEnumerator MoveMouse(Vector2 at)
    {
        InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
        yield return Wait(0.3);
    }

    static IEnumerator ClickMouse(Vector2 at)
    {
        InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = at }.WithButton(MouseButton.Left, true));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
        yield return Wait(0.3);
    }

    // 대사 창에 지금 보이는 줄의 글(빈칸, 줄바꿈, 꾸밈 태그를 뺀 것). 창이 꺼져 있거나 투명하면 빈 글.
    static string ShownLine()
    {
        foreach (LinePresenter presenter in UnityEngine.Object.FindObjectsByType<LinePresenter>(FindObjectsSortMode.None))
        {
            if (presenter == null || !presenter.isActiveAndEnabled || presenter.lineText == null) continue;
            if (!presenter.lineText.gameObject.activeInHierarchy) continue;
            CanvasGroup group = presenter.GetComponent<CanvasGroup>();
            if (group != null && group.alpha < 0.01f) continue;
            string text = Norm(presenter.lineText.text);
            if (text.Length > 0) return text;
        }
        return "";
    }

    static string Norm(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        s = Regex.Replace(s, "<[^>]*>", "");
        var sb = new StringBuilder(s.Length);
        foreach (char c in s) if (!char.IsWhiteSpace(c)) sb.Append(c);
        return sb.ToString();
    }

    // 대본 줄에서 말만 뗀다(ChoiceBranchFirstLine 과 같은 법).
    static string Body(string line)
    {
        string s = (line ?? "").Trim();
        if (s.StartsWith("->")) s = s.Substring(2).Trim();
        int tag = s.IndexOf(" #", StringComparison.Ordinal);
        if (tag >= 0) s = s.Substring(0, tag);
        int cond = s.IndexOf("<<", StringComparison.Ordinal);
        if (cond > 0) s = s.Substring(0, cond);
        int colon = s.IndexOf(": ", StringComparison.Ordinal);
        if (colon > 0 && colon <= 12) s = s.Substring(colon + 2);
        return s.Trim();
    }

    // 화면의 선택지 글과 같은 대본의 선택지 줄마다, 그 아래로 들여쓴 첫 대사 줄.
    static List<string> ExpectedFirstLines(string optionShown)
    {
        var script = new List<(int indent, string text)>();
        foreach (string raw in File.ReadAllLines(Path.GetFullPath(YarnPath)))
        {
            int indent = 0;
            int i = 0;
            for (; i < raw.Length && (raw[i] == ' ' || raw[i] == '\t'); i++) indent += raw[i] == '\t' ? 4 : 1;
            script.Add((indent, raw.Substring(i).TrimEnd()));
        }
        var found = new List<string>();
        string want = Norm(Body(optionShown));
        if (want.Length == 0) return found;
        for (int i = 0; i < script.Count; i++)
        {
            (int indent, string text) = script[i];
            if (!text.StartsWith("->") || Norm(Body(text)) != want) continue;
            for (int j = i + 1; j < script.Count; j++)
            {
                (int innerIndent, string inner) = script[j];
                if (inner.Length == 0 || inner.StartsWith("//")) continue;
                if (innerIndent <= indent) break;
                if (inner.StartsWith("<<")) continue;
                if (inner.StartsWith("->")) break;
                found.Add(Norm(Body(inner)));
                break;
            }
        }
        return found;
    }

    static bool Matches(string shown, List<string> expected)
    {
        if (shown.Length == 0) return false;
        foreach (string e in expected)
            if (e.Length > 0 && (shown.Contains(e) || (e.Contains(shown) && shown.Length >= e.Length / 2))) return true;
        return false;
    }

    [UnityTest]
    [Timeout(600000)]
    public IEnumerator PointerLeavesPickAndKeysChoose()
    {
        PlayerPrefs.DeleteKey(VnContinue.Key);
        PlayerPrefs.Save();
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        savedSettings = InputSystem.settings;
        if (savedSettings != null)
        {
            InputSettings settings = ScriptableObject.Instantiate(savedSettings);
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = settings;
        }
        mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
        keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();

        var failures = new List<string>();
        bool reached = false;
        try
        {
            AsyncOperation load = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (load != null && !load.isDone) yield return null;
            yield return WaitFor(() => ShownMenu() != null, 15);
            yield return Wait(1);
            VnMainMenu menu = ShownMenu();
            if (menu != null)
            {
                menu.StartNew();
                yield return WaitFor(() => ShownMenu() == null, 5);
                yield return Wait(1.5);

                // 첫 선택 창까지 Space 로 넘긴다.
                double began = Now;
                while (Options().Count == 0 && Now - began < 300)
                {
                    if (PuzzleFlow.IsRunning)
                    {
                        yield return Wait(1.5);
                        PuzzleFlow.Finish(true);
                        yield return Wait(1);
                        continue;
                    }
                    yield return PressKey(Key.Space);
                    yield return Wait(0.4);
                }
                reached = Options().Count > 0;
            }
            if (reached)
            {
                yield return Wait(1.2);
                List<OptionItem> options = Options();
                OptionItem first = options[0];
                OptionItem other = options[options.Count - 1];
                if (Selected() != first.gameObject) failures.Add("창이 뜬 뒤 첫 선택지가 골라져 있지 않음: " + Name(Selected()));

                // 포인터를 다른 선택지 위로, 창 밖으로 옮긴다.
                yield return MoveMouse(ScreenPos((RectTransform)other.transform));
                if (Selected() != first.gameObject) failures.Add("포인터를 선택지 '" + OptionText(other) + "' 위로 옮기자 고른 칸이 바뀜: " + Name(Selected()));
                yield return MoveMouse(new Vector2(Screen.width * 0.5f, Screen.height * 0.95f));
                if (Selected() != first.gameObject) failures.Add("포인터를 창 밖으로 옮기자 고른 칸이 바뀜: " + Name(Selected()));
                yield return MoveMouse(ScreenPos((RectTransform)first.transform));
                yield return MoveMouse(new Vector2(4, 4));
                if (Selected() != first.gameObject) failures.Add("포인터가 첫 선택지 위를 지나 밖으로 나가자 고른 칸이 바뀜: " + Name(Selected()));

                // 왼쪽 클릭으로는 고르지 않는다.
                yield return ClickMouse(ScreenPos((RectTransform)other.transform));
                if (Options().Count == 0) failures.Add("선택지를 마우스로 클릭하자 골라짐");
                else if (Selected() != first.gameObject) failures.Add("선택지를 클릭하자 고른 칸이 바뀜: " + Name(Selected()));
                if (Options().Count > 0)
                {
                    yield return ClickMouse(new Vector2(Screen.width * 0.5f, Screen.height * 0.95f));
                    if (Options().Count == 0) failures.Add("빈 곳 클릭에 선택 창이 닫힘");
                    else if (Selected() != first.gameObject) failures.Add("빈 곳을 클릭하자 고른 칸이 비거나 바뀜: " + Name(Selected()));
                }
                yield return MoveMouse(new Vector2(4, 4));

                // 화살표로 옮기고 Enter 로 정한다.
                options = Options();
                if (options.Count > 0)
                {
                    OptionItem pick = options[0];
                    if (options.Count > 1)
                    {
                        yield return PressKey(Key.DownArrow);
                        yield return Wait(0.2);
                        pick = options[1];
                        if (Selected() != pick.gameObject) failures.Add("아래 화살표로 둘째 선택지로 옮겨지지 않음: " + Name(Selected()));
                    }
                    string picked = OptionText(pick);
                    List<string> expected = ExpectedFirstLines(picked);
                    yield return PressKey(Key.Enter);
                    yield return WaitFor(() => Options().Count == 0, 3);
                    if (Options().Count > 0) failures.Add("Enter 로 선택지 '" + picked + "'가 정해지지 않음");
                    else if (expected.Count > 0)
                    {
                        var seen = new List<string>();
                        bool found = false;
                        double sent = Now;
                        while (Now - sent < FirstLineWait)
                        {
                            string shown = ShownLine();
                            if (shown.Length > 0 && (seen.Count == 0 || seen[seen.Count - 1] != shown)) seen.Add(shown);
                            if (Matches(shown, expected)) { found = true; break; }
                            yield return null;
                        }
                        if (!found)
                            failures.Add("Enter 로 고른 갈래 '" + picked + "'의 첫 줄이 대사 창에 보이지 않음. 기대: " + string.Join(" / ", expected)
                                + ", 보인 줄: " + (seen.Count == 0 ? "(없음)" : string.Join(" / ", seen)));
                    }
                }
            }
        }
        finally
        {
            try { if (savedSettings != null) InputSystem.settings = savedSettings; } catch (Exception) { }
            savedSettings = null;
        }
        yield return new ExitPlayMode();
        Assert.IsTrue(reached, "메인 메뉴에서 시작해 Space 로 넘겨도 선택 창이 뜨지 않음");
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }
}
