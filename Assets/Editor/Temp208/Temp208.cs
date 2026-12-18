// temp: 주문 208 3D 샘플 씬의 봇 대본을 한 번 만들고 돌리는 일회용 편집기 스크립트. 끝에 치운다.
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class Temp208
{
    const string Report = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/208d_run.txt";
    const string BotResult = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/208d_bot.txt";
    const string Mark = "run e2"; // e1은 FellFromLedge 뒤 플레이 중 도메인 다시 읽기로 봇이 끊겨 결과가 없었다
    const string ScenePath = "Assets/Scenes/Samples/ThirdPerson3D.unity";
    const string BotPath = "Assets/Editor/Temp208/ThirdPerson3D_Temp208.asset";
    static readonly StringBuilder sb = new StringBuilder();

    static Temp208() { EditorApplication.delayCall += Run; }

    static Type Find(string name)
    {
        return AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null);
    }

    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (File.Exists(Report) && File.ReadAllText(Report).Contains(Mark)) return;
        sb.AppendLine(Mark);
        File.WriteAllText(Report, sb.ToString());
        try
        {
            Scene open = SceneManager.GetActiveScene();
            if (open.isDirty)
            {
                sb.AppendLine("dirty scene dropped " + open.path);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
            Bot();
        }
        catch (Exception e) { sb.AppendLine("error " + e); }
        File.WriteAllText(Report, sb.ToString());
    }

    static void Bot()
    {
        var botType = Find("EditorBot.BotScript");
        var playBot = Find("EditorBot.PlayBot");
        sb.AppendLine("bot types " + (botType != null) + " " + (playBot != null) + " probe " + (Find("Probe208") != null));
        if (AssetDatabase.LoadMainAssetAtPath(BotPath) != null) AssetDatabase.DeleteAsset(BotPath);
        var bot = ScriptableObject.CreateInstance(botType);
        AssetDatabase.CreateAsset(bot, BotPath);
        var so = new SerializedObject(bot);
        so.FindProperty("startScene").stringValue = ScenePath;
        var steps = so.FindProperty("steps");
        // Player (0,0,-6), 카메라가 +z를 보는 처음 상태에서 W +z, D +x, A -x, S -z. 걷기 2.5.
        // Ramp30 x -6, z -0.6~2.0 높이 0~1.5. LedgeBlock x -8~-4, z 2~6, 윗면 1.5. Step1~4 x 6, z 0.2부터, StairsLanding z 2.6 윗면 0.8.
        var plan = new (string note, Key key, float hold, string member, string expected, float timeout)[]
        {
            ("서 있다가 땅에 닿음", Key.None, 0f, "Grounded", "True", 3f),
            ("평지를 W로 걷기 (z -5를 넘음)", Key.W, 2f, "WalkedForward", "True", 4f),
            ("A로 경사로 앞 x -6까지", Key.A, 5f, "AtRampX", "True", 7f),
            ("W로 경사로를 올라 LedgeBlock 위", Key.W, 6f, "OnLedge", "True", 8f),
            ("W로 턱 +z 가장자리(z 6)에서 떨어져 착지", Key.W, 5f, "FellFromLedge", "True", 7f),
            ("D로 가운데 x 0까지 (LedgeBlock 뒤쪽)", Key.D, 5f, "AtMiddleX", "True", 7f),
            ("S로 계단 앞 줄 z -1까지", Key.S, 6f, "BackSouth", "True", 8f),
            ("D로 계단 앞 x 6까지", Key.D, 4f, "AtStairsX", "True", 6f),
            ("W로 계단을 올라 StairsLanding", Key.W, 4f, "OnLanding", "True", 6f),
            ("Space로 점프해 뜸", Key.Space, 0.2f, "Airborne", "True", 2f),
            ("다시 땅에 닿음", Key.None, 0f, "Airborne", "False", 3f),
        };
        steps.arraySize = plan.Length;
        for (int i = 0; i < plan.Length; i++)
        {
            var e = steps.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("note").stringValue = plan[i].note;
            e.FindPropertyRelative("key").intValue = (int)plan[i].key;
            e.FindPropertyRelative("holdSeconds").floatValue = plan[i].hold;
            e.FindPropertyRelative("evidence").intValue = 2;
            e.FindPropertyRelative("sceneName").stringValue = "";
            e.FindPropertyRelative("valueType").stringValue = "Probe208";
            e.FindPropertyRelative("valueMember").stringValue = plan[i].member;
            e.FindPropertyRelative("expected").stringValue = plan[i].expected;
            e.FindPropertyRelative("timeoutSeconds").floatValue = plan[i].timeout;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        sb.AppendLine("bot steps " + plan.Length);
        playBot.GetMethod("Run", new[] { typeof(string), typeof(string), typeof(bool) }).Invoke(null, new object[] { BotPath, BotResult, true });
        sb.AppendLine("bot started");
    }
}
