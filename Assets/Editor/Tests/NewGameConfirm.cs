// 메인화면의 '처음부터'를 실제 단추(Button.onClick.Invoke)로 누를 때의 확인창을 걷는다.
// 저장이 있으면: 창이 뜨고 처음 골라진 단추는 아니오, 아니오와 Esc 와 아니오에서의 Enter 는 저장을 남기고 메인화면에 머물고, 예는 저장을 지우고 처음 노드에서 시작한다.
// 저장이 없으면: 창 없이 곧바로 처음 노드에서 시작한다.
// 키보드는 VnMainMenu.ConfirmKeyPressed 로 넘긴다(Update 가 키를 이것으로 바꾼다).
// 흐름은 ContinueFromMenu 를 따른다: VNMain.unity 를 열고 플레이 모드에 들어가 장면을 새로 불러 메인화면을 띄운다.
// 시험이 쓰는 PlayerPrefs(vn.progress, vn.spot)는 시작 때 적어 두고 끝에 되돌린다.
// call: unity-test <worktree> EditMode NewGameConfirm TestName
using System;
using System.Collections;
using System.Collections.Generic;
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

public class NewGameConfirm
{
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";

    static readonly List<string> failures = new List<string>();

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

    static DialogueRunner Runner() { return UnityEngine.Object.FindFirstObjectByType<DialogueRunner>(); }

    static VnMainMenu ShownMenu()
    {
        foreach (VnMainMenu m in UnityEngine.Object.FindObjectsByType<VnMainMenu>(FindObjectsSortMode.None))
            if (m != null && m.IsShown) return m;
        return null;
    }

    // 글이 label 인 보이는 단추.
    static Button FindButton(string label)
    {
        foreach (Button b in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            if (b == null || !b.gameObject.activeInHierarchy) continue;
            TMP_Text text = b.GetComponentInChildren<TMP_Text>(true);
            if (text != null && text.text.Trim() == label) return b;
        }
        return null;
    }

    static bool MessageShown()
    {
        foreach (TMP_Text t in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
            if (t != null && t.gameObject.activeInHierarchy && t.text == VnMainMenu.ConfirmText) return true;
        return false;
    }

    static IEnumerator FreshScene()
    {
        AsyncOperation load = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        while (load != null && !load.isDone) yield return null;
        yield return WaitFor(() => ShownMenu() != null, 15);
        yield return Wait(1);
    }

    static void PutSave()
    {
        VnContinue.Save(VnContinue.MinigameCleared);
    }

    // '처음부터' 단추를 누르고 창이 뜨는지 본다. 뜨면 메인화면을 돌려준다.
    static IEnumerator PressNewExpectConfirm(string name, VnMainMenu[] shown)
    {
        shown[0] = null;
        VnMainMenu menu = ShownMenu();
        if (menu == null) { failures.Add(name + ": 메인화면이 없다"); yield break; }
        Button cont = FindButton("이어하기");
        if (cont == null || !cont.interactable) { failures.Add(name + ": 저장이 있는데 '이어하기'가 꺼져 있다(또는 없다)"); yield break; }
        Button fresh = FindButton("처음부터");
        if (fresh == null) { failures.Add(name + ": '처음부터' 단추가 없다"); yield break; }
        fresh.onClick.Invoke();
        yield return Wait(0.5);
        if (!menu.IsShown) { failures.Add(name + ": 저장이 있는데 '처음부터'가 창 없이 시작했다"); yield break; }
        if (!menu.IsConfirmShown) { failures.Add(name + ": 확인창이 뜨지 않았다"); yield break; }
        if (!MessageShown()) failures.Add(name + ": 확인창의 두 줄 글이 보이지 않는다");
        if (FindButton(VnMainMenu.ConfirmYesLabel) == null) failures.Add(name + ": 확인창에 '예' 단추가 없다");
        if (FindButton(VnMainMenu.ConfirmNoLabel) == null) failures.Add(name + ": 확인창에 '아니오' 단추가 없다");
        if (menu.ConfirmSelected != VnMainMenu.ConfirmNoIndex) failures.Add(name + ": 처음 골라진 단추가 아니오가 아니다(" + menu.ConfirmSelected + ")");
        shown[0] = menu;
    }

    // 창이 닫히고, 메인화면이 그대로이고, 저장이 남았는지 본다.
    static void ExpectStayed(string name, VnMainMenu menu)
    {
        if (menu.IsConfirmShown) failures.Add(name + ": 확인창이 닫히지 않았다");
        if (!menu.IsShown) failures.Add(name + ": 메인화면을 떠났다");
        if (!string.IsNullOrEmpty(menu.StartedNode)) failures.Add(name + ": 대화가 시작됐다(" + menu.StartedNode + ")");
        if (VnContinue.Load() != VnContinue.MinigameCleared) failures.Add(name + ": 저장이 지워졌다(진행값 " + VnContinue.Load() + ")");
        Button cont = FindButton("이어하기");
        if (cont == null || !cont.interactable) failures.Add(name + ": 창을 닫은 뒤 '이어하기'가 꺼져 있다");
    }

    [UnityTest]
    [Timeout(600000)]
    public IEnumerator NewGameConfirmYesNoEscAndNoSave()
    {
        failures.Clear();
        int keptProgress = PlayerPrefs.GetInt(VnContinue.Key, VnContinue.None);
        string keptSpot = PlayerPrefs.GetString(VnChoiceSave.Key, "");

        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        var shown = new VnMainMenu[1];

        // 1. 저장이 있을 때 '아니오' 단추: 창만 닫히고 저장과 메인화면이 그대로다.
        PutSave();
        yield return FreshScene();
        yield return PressNewExpectConfirm("아니오", shown);
        if (shown[0] != null)
        {
            FindButton(VnMainMenu.ConfirmNoLabel).onClick.Invoke();
            yield return Wait(0.5);
            ExpectStayed("아니오", shown[0]);
        }

        // 2. Esc 는 아니오와 같다.
        yield return PressNewExpectConfirm("Esc", shown);
        if (shown[0] != null)
        {
            shown[0].ConfirmKeyPressed(VnMainMenu.ConfirmKey.Cancel);
            yield return Wait(0.5);
            ExpectStayed("Esc", shown[0]);
        }

        // 3. 화살표로 고르기: 왼쪽은 예, 오른쪽은 아니오, 위는 예, 아래는 아니오. 아니오를 고른 채 Enter 는 아니오다.
        yield return PressNewExpectConfirm("화살표", shown);
        if (shown[0] != null)
        {
            VnMainMenu menu = shown[0];
            menu.ConfirmKeyPressed(VnMainMenu.ConfirmKey.Left);
            if (menu.ConfirmSelected != VnMainMenu.ConfirmYesIndex) failures.Add("화살표: 왼쪽으로 예가 골라지지 않았다");
            menu.ConfirmKeyPressed(VnMainMenu.ConfirmKey.Right);
            if (menu.ConfirmSelected != VnMainMenu.ConfirmNoIndex) failures.Add("화살표: 오른쪽으로 아니오가 골라지지 않았다");
            menu.ConfirmKeyPressed(VnMainMenu.ConfirmKey.Up);
            if (menu.ConfirmSelected != VnMainMenu.ConfirmYesIndex) failures.Add("화살표: 위로 예가 골라지지 않았다");
            menu.ConfirmKeyPressed(VnMainMenu.ConfirmKey.Down);
            if (menu.ConfirmSelected != VnMainMenu.ConfirmNoIndex) failures.Add("화살표: 아래로 아니오가 골라지지 않았다");
            menu.ConfirmKeyPressed(VnMainMenu.ConfirmKey.Submit);
            yield return Wait(0.5);
            ExpectStayed("아니오에서 Enter", menu);
        }

        // 4. '예' 단추: 저장을 모두 지우고 처음 노드에서 시작한다.
        yield return PressNewExpectConfirm("예", shown);
        if (shown[0] != null)
        {
            VnMainMenu menu = shown[0];
            DialogueRunner runner = Runner();
            string startNode = runner != null ? runner.startNode : null;
            FindButton(VnMainMenu.ConfirmYesLabel).onClick.Invoke();
            yield return WaitFor(() => ShownMenu() == null, 5);
            if (menu.IsShown) failures.Add("예: 메인화면이 그대로다");
            if (menu.IsConfirmShown) failures.Add("예: 확인창이 그대로다");
            if (menu.StartedNode != startNode) failures.Add("예: 처음 노드(" + startNode + ")가 아니라 '" + menu.StartedNode + "'에서 시작했다");
            if (VnContinue.Load() != VnContinue.None) failures.Add("예: 진행값이 지워지지 않았다(" + VnContinue.Load() + ")");
            if (VnChoiceSave.HasSave) failures.Add("예: 이어하기 저장점이 지워지지 않았다");
        }

        // 5. 저장이 없을 때: 창 없이 곧바로 처음 노드에서 시작한다.
        VnContinue.Clear();
        yield return FreshScene();
        VnMainMenu fresh0 = ShownMenu();
        if (fresh0 == null) failures.Add("저장 없음: 메인화면이 없다");
        else
        {
            Button cont = FindButton("이어하기");
            if (cont == null || cont.interactable) failures.Add("저장 없음: '이어하기'가 켜져 있다(또는 없다)");
            DialogueRunner runner = Runner();
            string startNode = runner != null ? runner.startNode : null;
            Button fresh = FindButton("처음부터");
            if (fresh == null) failures.Add("저장 없음: '처음부터' 단추가 없다");
            else
            {
                fresh.onClick.Invoke();
                if (fresh0.IsConfirmShown) failures.Add("저장 없음: 확인창이 떴다");
                yield return WaitFor(() => ShownMenu() == null, 5);
                if (fresh0.IsShown) failures.Add("저장 없음: '처음부터'를 눌러도 메인화면이 그대로다");
                if (fresh0.StartedNode != startNode) failures.Add("저장 없음: 처음 노드(" + startNode + ")가 아니라 '" + fresh0.StartedNode + "'에서 시작했다");
            }
        }

        yield return new ExitPlayMode();
        PlayerPrefs.SetInt(VnContinue.Key, keptProgress);
        if (string.IsNullOrEmpty(keptSpot)) PlayerPrefs.DeleteKey(VnChoiceSave.Key); else PlayerPrefs.SetString(VnChoiceSave.Key, keptSpot);
        PlayerPrefs.Save();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }
}
