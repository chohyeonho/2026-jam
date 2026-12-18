// temp: 주문 209 2c단계. ChickxelAnimationSample 씬에서 봇 대본을 한 번 돌리는 일회용 편집기 스크립트. 올리는 가지에는 넣지 않는다.
// 앞 예 C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\166e_temp\Temp166e.cs를 따른다.
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using BeforeJam.Samples.ChickxelHero;

[InitializeOnLoad]
static class Temp209c
{
    const string Report = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/209c_run.txt";
    const string BotResult = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/209c_bot.txt";
    const string Track = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/209c_track.txt";
    const string Marker = "run c2";
    const string ScenePath = "Assets/Scenes/Samples/ChickxelAnimationSample.unity";
    const string BotPath = "Assets/Editor/Temp209c/Chickxel_Temp209c2.asset";
    const string Hero = "BeforeJam.Samples.ChickxelHero.ChickxelHeroController";
    const string Target = "BeforeJam.Samples.ChickxelHero.ChickxelTarget";
    static readonly StringBuilder sb = new StringBuilder();
    static readonly string[] States = { "Idle", "Walk", "Jump", "Attack", "idle", "walk", "jump", "attack" };
    static string lastKey = "";
    static float lastTime = -1f;

    static Temp209c()
    {
        EditorApplication.delayCall += Run;
        EditorApplication.update += Sample;
    }

    static Type Find(string name)
    {
        return AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null);
    }

    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (File.Exists(Report) && File.ReadAllText(Report).Contains(Marker)) return;
        sb.AppendLine(Marker);
        try { Bot(); }
        catch (Exception e) { sb.AppendLine("error " + e); }
        File.WriteAllText(Report, sb.ToString());
    }

    // 놀이 중 JamHero의 자리, Grounded, Animator 상태를 바뀔 때와 0.25초마다 적는다(읽기만 한다).
    static void Sample()
    {
        if (!EditorApplication.isPlaying) return;
        if (!File.Exists(Report) || File.Exists(BotResult)) return;
        var hero = UnityEngine.Object.FindFirstObjectByType<ChickxelHeroController>();
        if (hero == null) return;
        var anim = hero.GetComponentInChildren<Animator>();
        string state = "?";
        string moving = "?";
        if (anim != null && anim.runtimeAnimatorController != null)
        {
            var info = anim.GetCurrentAnimatorStateInfo(0);
            state = States.FirstOrDefault(s => info.IsName(s)) ?? ("hash " + info.shortNameHash);
            moving = anim.GetBool("IsMoving").ToString();
        }
        var target = UnityEngine.Object.FindFirstObjectByType<ChickxelTarget>();
        string key = hero.Grounded + " " + state + " " + moving + " " + hero.FacingLeft + " " + hero.AttackCount + " " + (target != null ? target.HitCount : -1);
        if (key == lastKey && Time.time - lastTime < 0.25f) return;
        lastKey = key;
        lastTime = Time.time;
        var p = hero.transform.position;
        File.AppendAllText(Track, "t " + Time.time.ToString("0.000") + " frame " + Time.frameCount + " x " + p.x.ToString("0.00") + " y " + p.y.ToString("0.00")
            + " Grounded " + hero.Grounded + " state " + state + " IsMoving " + moving + " FacingLeft " + hero.FacingLeft
            + " AttackCount " + hero.AttackCount + " HitCount " + (target != null ? target.HitCount.ToString() : "none") + "\n");
    }

    static void Bot()
    {
        var botType = Find("EditorBot.BotScript");
        var playBot = Find("EditorBot.PlayBot");
        sb.AppendLine("bot types " + (botType != null) + " " + (playBot != null));
        if (AssetDatabase.LoadMainAssetAtPath(BotPath) != null) AssetDatabase.DeleteAsset(BotPath);
        var bot = ScriptableObject.CreateInstance(botType);
        AssetDatabase.CreateAsset(bot, BotPath);
        var so = new SerializedObject(bot);
        so.FindProperty("startScene").stringValue = ScenePath;
        var steps = so.FindProperty("steps");
        // 땅: 바닥 윗면 y -3, Player (-5,-3), 발판 x 0..4 윗면 -1.75, 표적 x 6. 걷기 4/s, 점프 약 1.7.
        // 걸음은 키 하나만 누르므로, 서서 x 약 -1.5에서 뛰고 공중에서 D로 발판 위로 간다.
        // Animator 상태(Walk)를 볼 공개 속성은 없다(IsMoving은 Animator 파라미터일 뿐). 걷는 중의 증거는 비공개 필드 moveInput 1로 보고,
        // 상태 이름은 209c_track.txt에 따로 적는다.
        var plan = new (string note, Key key, float hold, string type, string member, string expected, float timeout)[]
        {
            ("서 있다가 땅에 닿음", Key.None, 0f, Hero, "Grounded", "True", 3f),
            // 첫 실행(209c_bot_run1.txt, 209c_track_run1.txt): 발판은 떠 있어 그 밑을 걸어 지나가고, 바닥은 x 약 7.8에서 끝난다.
            // D 0.85초가 1.08초로 늘어 x -0.93에서 뛰었고, Space와 D 사이에 0.33초 한 장이 끼어 D가 정점 뒤에 눌려
            // 발판 왼쪽 모서리(x -0.24, y -1.91)에 걸렸다가 바닥에 떨어졌다. 그 뒤 D는 발판 밑을 지나 바닥 끝 너머로 떨어졌다.
            // 고침: 걷기를 0.8초로(x 약 -1.6..-1.0에서 뜀), 공중 D를 0.8초로, 떨어진 뒤 표적 앞 걷기를 0.2초로.
            ("D로 오른쪽 걷기 0.8초(x 약 -1.6..-1.0까지)", Key.D, 0.8f, "", "", "", 3f),
            ("D를 누른 채 걷는 입력(moveInput 1)", Key.D, 0.1f, Hero, "moveInput", "1", 2f),
            ("오른쪽을 봄", Key.None, 0f, Hero, "FacingLeft", "False", 2f),
            ("발판 앞에서 Space로 뛰어오름", Key.Space, 0.1f, Hero, "Grounded", "False", 2f),
            ("공중에서 D로 발판 위로 0.8초", Key.D, 0.8f, "", "", "", 2f),
            ("발판에 착지", Key.None, 0f, Hero, "Grounded", "True", 3f),
            ("발판 끝 x 4 너머로 걸어 떨어짐", Key.D, 3f, Hero, "Grounded", "False", 4f),
            ("바닥에 착지", Key.None, 0f, Hero, "Grounded", "True", 3f),
            ("표적 앞(x 5.0..6.1)까지 D 0.2초", Key.D, 0.2f, "", "", "", 2f),
            ("표적 쪽(오른쪽)을 봄", Key.None, 0f, Hero, "FacingLeft", "False", 2f),
            ("J로 공격", Key.J, 0.1f, Hero, "AttackCount", "1", 2f),
            ("표적이 맞음", Key.None, 0f, Target, "HitCount", "1", 2f),
        };
        steps.arraySize = plan.Length;
        for (int i = 0; i < plan.Length; i++)
        {
            var e = steps.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("note").stringValue = plan[i].note;
            e.FindPropertyRelative("key").intValue = (int)plan[i].key;
            e.FindPropertyRelative("holdSeconds").floatValue = plan[i].hold;
            e.FindPropertyRelative("evidence").intValue = plan[i].member == "" ? 0 : 2;
            e.FindPropertyRelative("sceneName").stringValue = "";
            e.FindPropertyRelative("valueType").stringValue = plan[i].type;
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
