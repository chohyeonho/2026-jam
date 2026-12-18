// temp: 주문 166e 끝 표지를 씬에 두고 봇 대본을 한 번 돌리는 일회용 편집기 스크립트. 끝에 치운다.
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

[InitializeOnLoad]
static class Temp166e
{
    const string Mine = "C:/Users/robor/orca/workspaces/before-2026-jam/consumer-worker-185451-13";
    const string Report = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/166e_scene.txt";
    const string BotResult = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/166e_bot.txt";
    const string ScenePath = "Assets/Scenes/Samples/SideScroll.unity";
    const string BotPath = "Assets/Editor/Temp166e/SideScroll_Temp166e.asset";
    static readonly StringBuilder sb = new StringBuilder();

    static Temp166e() { EditorApplication.delayCall += Run; }

    static Type Find(string name)
    {
        return AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null);
    }

    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (File.Exists(Report) && File.ReadAllText(Report).Contains("run e1")) return;
        sb.AppendLine("run e1");
        try { PlaceEnd(); Bot(); }
        catch (Exception e) { sb.AppendLine("error " + e); }
        File.WriteAllText(Report, sb.ToString());
    }

    // 원본 Lv3.unity:161527-161583의 End (Idle) 프리팹 인스턴스(원본 End (Idle).prefab의 크기, 트리거 상자, EndCheckpointScript의 sceneName Lv2)를
    // 우리 씬의 오른쪽 끝(오른쪽 끝 벽 x 21 앞, 바닥 위)에 둔다. 그림은 원본 그림 대신 자리 그림이다.
    static void PlaceEnd()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var endType = Find("EndCheckpointScript");
        sb.AppendLine("end type " + (endType != null));
        var old = scene.GetRootGameObjects().FirstOrDefault(o => o.name == "End (Idle)");
        if (old != null) UnityEngine.Object.DestroyImmediate(old);
        var go = new GameObject("End (Idle)");
        go.transform.position = new Vector3(19.5f, -2.5f, 0f);
        go.transform.localScale = new Vector3(2.5f, 2.5f, 1f);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Samples/SideScroll/PlayerPlaceholder.png");
        r.color = new Color(0.3f, 0.8f, 0.4f, 1f);
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.offset = new Vector2(-0.03965497f, -0.21149114f);
        box.size = new Vector2(0.70919955f, 0.84138197f);
        var c = go.AddComponent(endType);
        var so = new SerializedObject(c);
        var p = so.FindProperty("sceneName");
        if (p != null) { p.stringValue = "Lv2"; so.ApplyModifiedPropertiesWithoutUndo(); }
        sb.AppendLine("end placed " + go.transform.position + " sprite " + (r.sprite != null) + " sceneName " + (p != null ? p.stringValue : "none"));
        var player = scene.GetRootGameObjects().FirstOrDefault(o => o.GetComponent("PlayerMovement") != null);
        sb.AppendLine("player tag " + (player != null ? player.tag : "none") + " at " + (player != null ? player.transform.position.ToString() : ""));
        var pc = player != null ? player.GetComponent<Collider2D>() : null;
        sb.AppendLine("player collider " + (pc != null ? pc.GetType().Name + " bounds " + pc.bounds : "none"));
        sb.AppendLine("in build settings Lv2 " + EditorBuildSettings.scenes.Any(s => s.path.EndsWith("/Lv2.unity")));
        sb.AppendLine("saved " + EditorSceneManager.SaveScene(scene));
        string root = Path.GetDirectoryName(Application.dataPath).Replace('\\', '/');
        File.Copy(root + "/" + ScenePath, Mine + "/" + ScenePath, true);
        sb.AppendLine("copied " + ScenePath);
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
        // 땅(씬을 만든 Temp166Scene의 Spans): 바닥 윗면 y -4, 발판 x -6~-2 y -2~-1, 발판 x 0~3 y 0~1, 벽 x 8~9 y -4~3.
        // 점프는 발판 밑이 아닌 x 약 -10에서 하고(앞 실행은 발판 x 0~3 밑에서 뛰어 머리를 박았다), 벽까지는 바닥으로 걷는다.
        var plan = new (string note, Key key, float hold, string member, float timeout)[]
        {
            ("서 있다가 땅에 닿음", Key.None, 0f, "IsGrounded", 3f),
            ("발판 앞(x 약 -10)까지 걷기 0.35초", Key.D, 0.35f, "", 2f),
            ("위에 발판이 없는 곳에서 점프", Key.Space, 0.2f, "IsJumping", 2f),
            ("공중에 0.8초", Key.None, 0.8f, "", 2f),
            ("착지", Key.None, 0f, "IsGrounded", 3f),
            ("두 발판 밑 바닥으로 걸어 벽(x 8)에 닿음", Key.D, 3f, "IsWall", 4f),
            ("벽 앞 땅에서 점프", Key.Space, 0.2f, "IsJumping", 2f),
            ("벽에 붙은 채 떠오름 0.15초", Key.None, 0.15f, "", 2f),
            ("벽에서 Space로 벽 점프", Key.Space, 0.2f, "IsWallJumping", 2f),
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
            e.FindPropertyRelative("valueType").stringValue = plan[i].member == "" ? "" : "PlayerMovement";
            e.FindPropertyRelative("valueMember").stringValue = plan[i].member;
            e.FindPropertyRelative("expected").stringValue = plan[i].member == "" ? "" : "True";
            e.FindPropertyRelative("timeoutSeconds").floatValue = plan[i].timeout;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        sb.AppendLine("bot steps " + plan.Length);
        playBot.GetMethod("Run", new[] { typeof(string), typeof(string), typeof(bool) }).Invoke(null, new object[] { BotPath, BotResult, true });
        sb.AppendLine("bot started");
    }
}
