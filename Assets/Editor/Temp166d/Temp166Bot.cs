// temp: 주문 166 횡스크롤 씬을 봇(PR 17 PlayBot)으로 한 번 돌리는 일회용 편집기 스크립트. 끝에 지운다.
using System.IO;
using EditorBot;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

[InitializeOnLoad]
static class Temp166Bot
{
    const string Result = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/166c_bot.txt";
    const string AssetPath = "Assets/Editor/Temp166d/SideScroll_Temp166.asset";

    static Temp166Bot() { EditorApplication.delayCall += Go; }

    static BotStep Step(string note, Key key, float hold, string member, string expected, float timeout)
    {
        var s = new BotStep { note = note, key = key, holdSeconds = hold, timeoutSeconds = timeout };
        if (member != null)
        {
            s.evidence = BotEvidence.Value; s.valueType = "PlayerMovement"; s.valueMember = member; s.expected = expected;
        }
        return s;
    }

    static void Go()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(Result)) return;
        File.WriteAllText(Result, "temp166 bot starting\n");
        var bot = ScriptableObject.CreateInstance<BotScript>();
        bot.startScene = "Assets/Scenes/Samples/SideScroll.unity";
        bot.steps.Add(Step("서 있다가 땅에 닿음", Key.None, 0f, "IsGrounded", "True", 5f));
        bot.steps.Add(Step("오른쪽으로 걷기 1.5초", Key.D, 1.5f, null, null, 5f));
        bot.steps.Add(Step("점프", Key.Space, 0.15f, "IsJumping", "True", 3f));
        bot.steps.Add(Step("착지", Key.None, 0f, "IsGrounded", "True", 5f));
        bot.steps.Add(Step("오른쪽으로 걸어 벽에 닿음", Key.D, 8f, "IsWall", "True", 10f));
        bot.steps.Add(Step("벽 앞에서 점프", Key.Space, 0.15f, "IsJumping", "True", 3f));
        bot.steps.Add(Step("벽에 붙음", Key.D, 1f, "IsWall", "True", 3f));
        bot.steps.Add(Step("벽 점프", Key.Space, 0.15f, "IsWallJumping", "True", 3f));
        if (AssetDatabase.LoadAssetAtPath<BotScript>(AssetPath) != null) AssetDatabase.DeleteAsset(AssetPath);
        AssetDatabase.CreateAsset(bot, AssetPath);
        AssetDatabase.SaveAssets();
        PlayBot.Run(AssetPath, Result, true);
    }
}
