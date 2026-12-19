// 대화에서 미니게임으로, 미니게임에서 대화로 넘어가는 동안 매 프레임 그리는 카메라가 하나 이상 있는지 본다.
// 없으면 편집기는 그 프레임에 'Display 1 No cameras rendering'을 띄우고 빌드는 깜빡인다(현호님 12-19 09:55).
// 흐름은 ContinueFromMenu 와 NoUntieRealPlay 를 따른다: VNMain.unity 를 열고 플레이 모드에 들어가 메인화면을 StartNew 로 넘긴 뒤,
// PuzzleCommand.RunPuzzle(1) 로 미니게임을 열고, 열린 뒤 PuzzleFlow.Finish(true) 로 대화로 돌아온다.
// 세는 카메라: 켜져 있고 활성인 게임 카메라 가운데 targetTexture 없이 화면(Display 1)에 그리는 것.
// call: unity-test <worktree> EditMode AlwaysOneCamera TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BeforeJam.Core;
using BeforeJam.Flow;
using BeforeJam.VN;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class AlwaysOneCamera
{
    const string Folder = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    static string Report => Folder + "전환_카메라_기록.txt";

    static readonly List<string> empties = new List<string>();
    static int frames;

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + Environment.NewLine); } catch (Exception) { }
    }

    static double Now => EditorApplication.timeSinceStartup;

    // 화면에 그리는 켜진 카메라 수와 그 이름들.
    static int ScreenCameras(out string names)
    {
        int n = 0;
        var list = new List<string>();
        foreach (Camera cam in Camera.allCameras)
        {
            if (cam == null || !cam.isActiveAndEnabled || cam.targetTexture != null || cam.targetDisplay != 0) continue;
            if (cam.cameraType != CameraType.Game) continue;
            n++;
            list.Add(cam.name + " (" + cam.gameObject.scene.name + ")");
        }
        names = string.Join(", ", list);
        return n;
    }

    // 한 프레임을 넘기고, 그 프레임의 카메라 수를 센다. 0이면 기록한다.
    static IEnumerator Step(string phase)
    {
        yield return null;
        frames++;
        int n = ScreenCameras(out string names);
        if (n < 1)
        {
            string at = phase + ": " + frames + "번째 프레임에 그리는 카메라가 없다 (장면 " + SceneList() + ", 미니게임 열림=" + PuzzleFlow.IsRunning + ")";
            if (empties.Count < 20) Append("   " + at);
            empties.Add(at);
        }
    }

    static IEnumerator StepUntil(string phase, Func<bool> done, double max)
    {
        double began = Now;
        while (!done() && Now - began < max) yield return Step(phase);
    }

    static IEnumerator StepFor(string phase, double seconds)
    {
        double began = Now;
        while (Now - began < seconds) yield return Step(phase);
    }

    static string SceneList()
    {
        var names = new List<string>();
        for (int i = 0; i < SceneManager.sceneCount; i++) names.Add(SceneManager.GetSceneAt(i).name);
        return string.Join("+", names);
    }

    static VnMainMenu ShownMenu()
    {
        foreach (VnMainMenu m in UnityEngine.Object.FindObjectsByType<VnMainMenu>(FindObjectsSortMode.None))
            if (m != null && m.IsShown) return m;
        return null;
    }

    [UnityTest]
    [Timeout(300000)]
    public IEnumerator PuzzleSwapKeepsACamera()
    {
        empties.Clear();
        frames = 0;
        try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
        Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " AlwaysOneCamera");
        int keptProgress = PlayerPrefs.GetInt(VnContinue.Key, VnContinue.None);
        string keptSpot = PlayerPrefs.GetString(VnChoiceSave.Key, "");
        VnContinue.Clear();

        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        bool opened = false;
        bool closed = false;
        try
        {
            yield return StepFor("시작", 1.5);
            VnMainMenu menu = ShownMenu();
            if (menu != null)
            {
                menu.StartNew();
                yield return StepUntil("새로 시작", () => ShownMenu() == null, 5);
            }
            yield return StepFor("대화", 1.5);
            ScreenCameras(out string vnNames);
            Append("대화 중 카메라: " + vnNames + ", 장면 " + SceneList());

            PuzzleCommand command = UnityEngine.Object.FindFirstObjectByType<PuzzleCommand>();
            Assert.IsNotNull(command, "VNMain 에 PuzzleCommand 가 없다");
            int scenesBefore = SceneManager.sceneCount;

            // 대화에서 미니게임으로: 암전, VN 카메라 끔, 퍼즐 장면 더해 열기, 밝히기.
            _ = command.RunPuzzle(1);
            yield return StepUntil("대화에서 미니게임으로", () => PuzzleFlow.IsRunning && SceneManager.sceneCount > scenesBefore && !ScreenFade.Instance.IsDark, 20);
            opened = PuzzleFlow.IsRunning && SceneManager.sceneCount > scenesBefore;
            yield return StepFor("미니게임", 1.5);
            ScreenCameras(out string puzzleNames);
            Append("미니게임 열림=" + opened + ", 카메라: " + puzzleNames + ", 장면 " + SceneList());

            // 미니게임에서 대화로: 암전, 퍼즐 장면 내리기, VN 카메라 켬.
            if (opened)
            {
                PuzzleFlow.Finish(true);
                yield return StepUntil("미니게임에서 대화로", () => SceneManager.sceneCount <= scenesBefore, 20);
                closed = SceneManager.sceneCount <= scenesBefore;
                yield return StepFor("대화로 돌아온 뒤", 2);
                ScreenCameras(out string backNames);
                Append("대화로 돌아옴=" + closed + ", 카메라: " + backNames + ", 장면 " + SceneList());
            }
        }
        finally
        {
            Append("센 프레임 " + frames + ", 카메라 없는 프레임 " + empties.Count);
        }

        yield return new ExitPlayMode();
        PlayerPrefs.SetInt(VnContinue.Key, keptProgress);
        if (keptSpot.Length > 0) PlayerPrefs.SetString(VnChoiceSave.Key, keptSpot); else PlayerPrefs.DeleteKey(VnChoiceSave.Key);
        PlayerPrefs.Save();

        Assert.IsTrue(opened, "미니게임이 열리지 않았다");
        Assert.IsTrue(closed, "미니게임 장면이 내려가지 않았다");
        Assert.IsEmpty(empties, string.Join(Environment.NewLine, empties));
    }
}
