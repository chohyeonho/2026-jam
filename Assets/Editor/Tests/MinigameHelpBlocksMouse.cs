// 미니게임 조작 안내가 떠 있는 동안 미니게임의 마우스 입력이 모두 막히는지 본다(현호님 12-19 09:25).
// VNMain.unity 를 플레이 모드로 열고 대본의 <<puzzle 1>> 과 같은 길(PuzzleCommand.RunPuzzle)로 미니게임을 연 뒤, Input System 에 실제 마우스 입력을 넣는다:
// 공 위 왼쪽 끌기(빗기), 오른쪽 끌기(돌리기), 단추 없이 마우스 옮기기(빗 따라오기, 꼬리 빛 올림), 안내 창 자리 왼쪽 클릭(넘김).
// 떠 있는 동안 털(붓이 털을 바꾼 횟수), 고양이 돌림, 꼬리(당긴 양, 꼬리 빛 올림), 빗 자리, 안내 화면 번호, 시간이 그대로인지 본다.
// 그다음 Space 로 안내를 닫고, 같은 오른쪽 끌기가 이제 공을 돌리고 꼬리 빛 올림과 빗 따라오기가 다시 받는지 보아, 넣은 입력이 실제로 게임에 닿았음을 확인한다.
// 시험 동안만 Input System 설정의 사본을 걸어(NoUntieRealPlay 와 같다) 게임 화면에 초점이 없어도 넣은 입력이 게임에 가게 하고, 끝나면 원래 설정으로 돌린다.
// call: unity-test <worktree> EditMode MinigameHelpBlocksMouse TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BeforeJam.Flow;
using BeforeJam.HairyBall;
using BeforeJam.HairyBall.Comb;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

public class MinigameHelpBlocksMouse
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    static string Report => Folder + "설명창_마우스막기_기록.txt";

    static Mouse mouse;
    static Keyboard keyboard;
    static InputSettings savedSettings;
    static Vector2 lastPos;

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static void OnLog(string condition, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) Append("CONSOLE " + type + ": " + condition);
    }

    static double Now => EditorApplication.timeSinceStartup;

    static IEnumerator Wait(double seconds)
    {
        double t = Now;
        while (Now - t < seconds) yield return null;
    }

    // 마우스를 pos 로 옮기고 단추 상태를 넣는다. delta 는 앞 자리에서 옮긴 만큼이다.
    static void Send(Vector2 pos, bool left, bool right)
    {
        var state = new MouseState { position = pos, delta = pos - lastPos };
        if (left) state = state.WithButton(MouseButton.Left, true);
        if (right) state = state.WithButton(MouseButton.Right, true);
        InputSystem.QueueStateEvent(mouse, state);
        lastPos = pos;
    }

    // from 에서 누르고 steps 프레임에 걸쳐 to 까지 끈 뒤 놓는다. left, right 가 둘 다 false 면 단추 없이 옮기기(올림)다.
    static IEnumerator Drag(Vector2 from, Vector2 to, bool left, bool right, int steps)
    {
        Send(from, false, false);
        yield return null;
        Send(from, left, right);
        yield return null;
        yield return null;
        for (int i = 1; i <= steps; i++)
        {
            Send(Vector2.Lerp(from, to, i / (float)steps), left, right);
            yield return null;
        }
        Send(to, false, false);
        yield return null;
        yield return null;
    }

    static IEnumerator PressSpace()
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
        yield return null;
    }

    [UnityTest]
    [Timeout(300000)]
    public IEnumerator HelpBlocksEveryMouseInput()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            try { if (File.Exists(Report)) File.Delete(Report); } catch (Exception) { }
            Append("run at " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;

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
        lastPos = mouse.position.ReadValue();

        var failures = new List<string>();
        TailGlow glow = null;
        try
        {
            yield return Wait(1.0);
            PuzzleCommand command = UnityEngine.Object.FindAnyObjectByType<PuzzleCommand>();
            Assert.IsNotNull(command, "PuzzleCommand 가 VNMain 에 없다");
            _ = command.RunPuzzle(1);

            MinigameHelp help = null;
            double t0 = Now;
            while (Now - t0 < 15 && (help == null || !help.IsShowing))
            {
                help = UnityEngine.Object.FindAnyObjectByType<MinigameHelp>();
                yield return null;
            }
            Assert.IsTrue(help != null && help.IsShowing, "미니게임에 들어와도 안내가 뜨지 않았다");
            // 화면이 밝아지기를 기다린다.
            yield return Wait(1.5);

            HairyBallBootstrap boot = UnityEngine.Object.FindAnyObjectByType<HairyBallBootstrap>();
            HairyBallBrush brush = UnityEngine.Object.FindAnyObjectByType<HairyBallBrush>();
            OrbitCamera orbit = UnityEngine.Object.FindAnyObjectByType<OrbitCamera>();
            TailPullLayer pull = UnityEngine.Object.FindAnyObjectByType<TailPullLayer>();
            CombCursor comb = UnityEngine.Object.FindAnyObjectByType<CombCursor>();
            glow = UnityEngine.Object.FindAnyObjectByType<TailGlow>();
            Assert.IsNotNull(brush, "붓(HairyBallBrush)이 없다");
            Assert.IsNotNull(orbit, "OrbitCamera 가 없다");
            Assert.IsNotNull(orbit.Target, "OrbitCamera 의 공이 없다");
            Append("찾음: boot " + (boot != null) + " pull " + (pull != null) + " comb " + (comb != null) + " glow " + (glow != null) + " 화면 " + Screen.width + "x" + Screen.height);
            if (!MinigameHelp.BlocksMouse) failures.Add("안내가 떠 있는데 MinigameHelp.BlocksMouse 가 false 다");

            Camera cam = orbit.GetComponent<Camera>();
            if (cam == null) cam = Camera.main;
            Vector2 center = cam != null ? (Vector2)cam.WorldToScreenPoint(orbit.Target.position) : new Vector2(Screen.width, Screen.height) * 0.5f;
            float r = Screen.height * 0.12f;

            int changes0 = brush.FieldChanges;
            Quaternion turn0 = orbit.Target.rotation;
            float pulled0 = pull != null ? pull.Pulled : 0f;
            int page0 = help.Page;
            Vector2 comb0 = comb != null && comb.CombRect != null ? comb.CombRect.anchoredPosition : Vector2.zero;
            if (glow != null) glow.HoverForCheck = true;

            // 공 위 왼쪽 끌기(빗기), 공 위 오른쪽 끌기(돌리기), 단추 없이 옮기기(올림).
            bool combing = false;
            Send(center + Vector2.left * r, false, false);
            yield return null;
            Send(center + Vector2.left * r, true, false);
            yield return null;
            for (int i = 1; i <= 20; i++)
            {
                Send(Vector2.Lerp(center + Vector2.left * r, center + Vector2.right * r, i / 20f), true, false);
                yield return null;
                combing |= brush.IsCombing;
            }
            Send(center + Vector2.right * r, false, false);
            yield return null;
            yield return Drag(center, center + new Vector2(r * 1.5f, r), false, true, 20);
            yield return Drag(center + Vector2.down * r, center + Vector2.up * r, false, false, 20);
            bool glowHover = glow != null && glow.IsHovered;
            Vector2 comb1 = comb != null && comb.CombRect != null ? comb.CombRect.anchoredPosition : Vector2.zero;

            // 안내 창 자리(화면 아래 가운데)를 왼쪽 클릭 세 번.
            Vector2 box = new Vector2(Screen.width * 0.5f, Screen.height * 0.15f);
            for (int i = 0; i < 3; i++) yield return Drag(box, box, true, false, 1);

            int changes1 = brush.FieldChanges;
            float turned = Quaternion.Angle(turn0, orbit.Target.rotation);
            float pulled1 = pull != null ? pull.Pulled : 0f;
            string elapsed = boot != null && boot.Health != null ? boot.Health.Elapsed.ToString("0.000") : "?";
            Append("떠 있는 동안: 붓 바꿈 " + changes0 + "->" + changes1 + " 빗는중 " + combing + " 돌림 " + turned.ToString("0.000") + "도 당김 " + pulled0 + "->" + pulled1
                + " 꼬리빛올림 " + glowHover + " 빗 " + comb0 + "->" + comb1 + " 안내 " + help.IsShowing + " 화면 " + page0 + "->" + help.Page + " 시간 " + elapsed);

            if (changes1 != changes0 || combing) failures.Add("안내가 떠 있는데 왼쪽 끌기로 털이 빗겼다");
            if (turned > 0.01f) failures.Add("안내가 떠 있는데 오른쪽 끌기로 고양이가 돌았다(" + turned + "도)");
            if (Mathf.Abs(pulled1 - pulled0) > 1e-6f) failures.Add("안내가 떠 있는데 꼬리 당긴 양이 바뀌었다");
            if (glowHover) failures.Add("안내가 떠 있는데 꼬리 빛이 마우스 올림을 받았다");
            if (comb != null && (comb1 - comb0).sqrMagnitude > 0.01f) failures.Add("안내가 떠 있는데 빗이 마우스를 따라왔다");
            if (!help.IsShowing || help.Page != page0) failures.Add("왼쪽 클릭으로 안내 대화창이 넘어갔다");
            if (boot != null && boot.Health != null && boot.Health.Elapsed > 1e-4f) failures.Add("안내가 떠 있는데 시간이 흘렀다(" + elapsed + "초)");

            // Space 로 닫는다.
            for (int i = 0; i < 12 && help.IsShowing; i++) yield return PressSpace();
            yield return Wait(0.2);
            Append("Space 뒤: 안내 " + help.IsShowing + " BlocksMouse " + MinigameHelp.BlocksMouse + " 붓 막힘 " + brush.HelpBlocked);
            if (help.IsShowing) failures.Add("Space 로 안내가 닫히지 않았다");
            if (MinigameHelp.BlocksMouse) failures.Add("안내를 닫았는데 BlocksMouse 가 true 다");

            // 닫은 뒤에는 같은 입력이 받힌다(넣은 입력이 게임에 닿는지 보는 대조).
            Quaternion turn1 = orbit.Target.rotation;
            yield return Drag(center, center + new Vector2(r * 1.5f, r), false, true, 20);
            float turnedAfter = Quaternion.Angle(turn1, orbit.Target.rotation);
            yield return Drag(center + Vector2.up * r, center + Vector2.down * r, false, false, 20);
            bool glowHoverAfter = glow != null && glow.IsHovered;
            Vector2 comb2 = comb != null && comb.CombRect != null ? comb.CombRect.anchoredPosition : Vector2.zero;
            Append("닫은 뒤: 돌림 " + turnedAfter.ToString("0.000") + "도 꼬리빛올림 " + glowHoverAfter + " 빗 " + comb1 + "->" + comb2);
            if (turnedAfter < 1f) failures.Add("안내를 닫은 뒤에도 오른쪽 끌기로 고양이가 돌지 않았다(넣은 입력이 게임에 닿지 않았을 수 있다)");
            if (glow != null && !glowHoverAfter) failures.Add("안내를 닫은 뒤에도 꼬리 빛 올림이 받히지 않았다");
            if (comb != null && (comb2 - comb1).sqrMagnitude < 1f) failures.Add("안내를 닫은 뒤에도 빗이 마우스를 따라오지 않았다");
        }
        finally
        {
            if (glow != null) glow.HoverForCheck = null;
            try { if (savedSettings != null) InputSystem.settings = savedSettings; }
            catch (Exception e) { Append("입력 설정 되돌리기에서 예외(건너뜀): " + e.GetType().Name + " " + e.Message); }
            savedSettings = null;
            Application.logMessageReceived -= OnLog;
        }
        foreach (string f in failures) Append("FAIL " + f);
        yield return new ExitPlayMode();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }
}
