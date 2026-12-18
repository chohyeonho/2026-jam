// temp: order 189 2단계(189d). 확인 편집기가 만든 .meta를 일꾼 worktree(Mine)로 되돌리고, 그림 셋의 TextureImporter를 맞추고, Alice.yarnproject를 만든다. 끝에 치운다.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

static class Temp189dMeta
{
    const string Mine = "C:/Users/robor/orca/workspaces/before-2026-jam/consumer-worker-192055-23/";
    const string Log = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/189d_meta.txt";
    const string Done = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/189d_meta.done";
    const string ProjectPath = "Assets/ScriptableObjects/Stage/Alice/Alice.yarnproject";

    static readonly string[] Pictures =
    {
        "Assets/Art/Stage/Alice/Alice_normal.png",
        "Assets/Art/Stage/Alice/Bg_clearing.png",
        "Assets/Art/Stage/Alice/WhiteRabbit_normal.png",
    };

    static readonly string[] Others =
    {
        "Assets/Art",
        "Assets/Art/Stage",
        "Assets/Art/Stage/Alice",
        "Assets/ScriptableObjects/Stage",
        "Assets/ScriptableObjects/Stage/Alice",
        "Assets/ScriptableObjects/Stage/Alice/Alice_Scene01_Clearing.yarn",
        "Assets/ScriptableObjects/Stage/VisualNovelSample.yarn",
        "Assets/Scripts/Bootstrap",
        "Assets/Scripts/Bootstrap/AliceSampleBootstrap.cs",
        "Assets/Scripts/Core",
        "Assets/Scripts/Core/AimChoice",
        "Assets/Scripts/Core/AimChoice/AimChoiceSettings.cs",
        "Assets/Scripts/Core/AimChoice/AimRules.cs",
        "Assets/Scripts/UI",
        "Assets/Scripts/UI/AimChoice",
        "Assets/Scripts/UI/AimChoice/AimChoicePresenter.cs",
        "Assets/Scripts/UI/AimChoice/AimTarget.cs",
        "Assets/Scripts/UI/AimChoice/ClockWindow.cs",
        "Assets/Scripts/UI/AimChoice/WindowCommands.cs",
    };

    const string ProjectText =
        "{\n" +
        "  \"projectFileVersion\": 3,\n" +
        "  \"sourceFiles\": [\n" +
        "    \"Alice_Scene01_Clearing.yarn\"\n" +
        "  ],\n" +
        "  \"excludeFiles\": [\n" +
        "    \"~/*\"\n" +
        "  ],\n" +
        "  \"localisation\": {},\n" +
        "  \"baseLanguage\": \"ko\",\n" +
        "  \"definitions\": null,\n" +
        "  \"compilerOptions\": {}\n" +
        "}\n";

    static void L(string s) { File.AppendAllText(Log, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + s + "\n"); }

    [InitializeOnLoadMethod]
    static void Hook()
    {
        if (File.Exists(Done)) return;
        EditorApplication.delayCall += Run;
    }

    static void OnLog(string message, string stack, LogType type)
    {
        if (type == LogType.Log) return;
        L("편집기 " + type + ": " + message);
    }

    static string Root() { return Path.GetDirectoryName(Application.dataPath).Replace('\\', '/') + "/"; }

    static void BackMeta(string path, bool overwrite)
    {
        string from = Root() + path + ".meta";
        string to = Mine + path + ".meta";
        string guid = AssetDatabase.AssetPathToGUID(path);
        if (!File.Exists(from)) { L("meta 없음(편집기 쪽): " + path); return; }
        if (File.Exists(to) && !overwrite) { L("meta 있음(Mine 쪽, 그대로 둠): " + path + " 편집기 GUID " + guid); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(to));
        File.Copy(from, to, true);
        L("meta 되돌림: " + path + " GUID " + guid);
    }

    static void Run()
    {
        if (File.Exists(Done)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += Run; return; }
        File.WriteAllText(Done, DateTime.Now.ToString("o"));
        Application.logMessageReceived += OnLog;
        try
        {
            L("시작: dataPath " + Application.dataPath);
            var scene = SceneManager.GetActiveScene();
            if (scene.isDirty)
            {
                L("열린 씬이 dirty라 저장하지 않고 버린다: " + scene.path);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }

            foreach (var p in Pictures)
            {
                AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (ti == null) { L("TextureImporter 없음: " + p); continue; }
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.filterMode = FilterMode.Bilinear;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
                L("그림 맞춤: " + p + " Sprite Single Bilinear None Mip끔");
                BackMeta(p, true);
            }

            foreach (var p in Others)
            {
                if (!p.EndsWith(".cs") && !p.EndsWith(".yarn")) { BackMeta(p, false); continue; }
                AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
                BackMeta(p, false);
            }

            string full = Root() + ProjectPath;
            if (!File.Exists(full)) { File.WriteAllText(full, ProjectText); L("yarnproject 씀: " + full); }
            else L("yarnproject 있음(편집기 쪽): " + full);
            AssetDatabase.ImportAsset(ProjectPath, ImportAssetOptions.ForceSynchronousImport);
            var imp = AssetImporter.GetAtPath(ProjectPath);
            L("yarnproject 임포터: " + (imp == null ? "없음" : imp.GetType().FullName));
            var main = AssetDatabase.LoadMainAssetAtPath(ProjectPath);
            L("yarnproject 주 에셋: " + (main == null ? "없음" : main.GetType().FullName));
            Directory.CreateDirectory(Path.GetDirectoryName(Mine + ProjectPath));
            File.Copy(full, Mine + ProjectPath, true);
            L("yarnproject 되돌림: " + ProjectPath);
            BackMeta(ProjectPath, true);
            L("끝");
        }
        catch (Exception ex)
        {
            L("예외: " + ex);
        }
        finally
        {
            Application.logMessageReceived -= OnLog;
        }
    }
}
