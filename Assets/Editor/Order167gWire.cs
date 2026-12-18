// 주문 167 2c단계 일회용 스크립트 둘째. TopDown.unity의 TopDownBootstrap 칸을 씬의 부품과 값 에셋으로 잇고, 요약을 167f_scene.txt 끝에 더한다.
// Slime은 SlimeDamageSettings를 쓰므로 damageZones에 넣지 않는다(넣으면 Init이 ChaserSettings로 덮는다). 다음 커밋에서 치운다.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class Order167gWire
{
    const string Mine = @"C:\Users\robor\orca\workspaces\before-2026-jam\consumer-worker-194015-29";
    const string LogPath = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\167f_scene.txt";
    const string Marker = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\167g_wire.marker";
    const string SoDir = "Assets/ScriptableObjects/TopDown";
    const string ScenePath = "Assets/Scenes/Samples/TopDown.unity";
    static readonly StringBuilder log = new StringBuilder();

    static Order167gWire()
    {
        if (File.Exists(Marker)) return;
        EditorApplication.delayCall += Run;
    }

    static void L(string s) { log.AppendLine(s); }
    static string F(float f) { return f.ToString("G9", CultureInfo.InvariantCulture); }
    static string V3(Vector3 v) { return "(" + F(v.x) + ", " + F(v.y) + ", " + F(v.z) + ")"; }

    static string PathOf(Transform t)
    {
        string s = t.name;
        while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    static void Run()
    {
        if (File.Exists(Marker)) return;
        File.WriteAllText(Marker, DateTime.Now.ToString("s", CultureInfo.InvariantCulture));
        L("");
        L("=== 167g wire, " + DateTime.Now.ToString("s", CultureInfo.InvariantCulture));
        try { Work(); }
        catch (Exception e) { L("EXCEPTION " + e); }
        File.AppendAllText(LogPath, log.ToString(), new UTF8Encoding(false));
    }

    static List<T> Find<T>(Scene scene) where T : Component
    {
        var r = new List<T>();
        foreach (var root in scene.GetRootGameObjects()) r.AddRange(root.GetComponentsInChildren<T>(true));
        return r;
    }

    static void SetArray(SerializedObject so, string name, List<UnityEngine.Object> items)
    {
        var p = so.FindProperty(name);
        p.arraySize = items.Count;
        for (int i = 0; i < items.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        var names = new List<string>();
        foreach (var o in items) names.Add(((Component)o).gameObject.name);
        L("  " + name + " = " + items.Count + ": " + string.Join(", ", names.ToArray()));
    }

    static void SetOne(SerializedObject so, string name, UnityEngine.Object o)
    {
        so.FindProperty(name).objectReferenceValue = o;
        L("  " + name + " = " + (o == null ? "none" : o.name));
    }

    static void Work()
    {
        if (SceneManager.GetActiveScene().isDirty)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            L("open scene was dirty, dropped with NewScene(EmptyScene, Single)");
        }
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var boots = Find<TopDownBootstrap>(scene);
        if (boots.Count != 1) { L("bootstraps found: " + boots.Count); return; }
        var so = new SerializedObject(boots[0]);
        L("TopDownBootstrap on " + PathOf(boots[0].transform) + ":");
        SetOne(so, "playerSettings", AssetDatabase.LoadMainAssetAtPath(SoDir + "/TopDownMoveSettings.asset"));
        SetOne(so, "chaserSettings", AssetDatabase.LoadMainAssetAtPath(SoDir + "/ChaserSettings.asset"));
        SetOne(so, "pickupSettings", AssetDatabase.LoadMainAssetAtPath(SoDir + "/PickupSettings.asset"));
        SetOne(so, "coreSettings", AssetDatabase.LoadMainAssetAtPath(SoDir + "/CoreSettings.asset"));
        Health health = null;
        foreach (var h in Find<Health>(scene)) if (h.gameObject.CompareTag("Player")) { health = h; break; }
        SetOne(so, "playerHealth", health);
        var pcs = Find<TopDownPlayerController>(scene);
        SetOne(so, "playerController", pcs.Count > 0 ? pcs[0] : null);
        var enemies = new List<UnityEngine.Object>();
        foreach (var e in Find<ChaserEnemy>(scene)) enemies.Add(e);
        SetArray(so, "enemies", enemies);
        var zones = new List<UnityEngine.Object>();
        foreach (var z in Find<DamageZone>(scene))
        {
            if (z.gameObject.name == "Slime") { L("  Slime left out of damageZones (keeps SlimeDamageSettings)"); continue; }
            zones.Add(z);
        }
        SetArray(so, "damageZones", zones);
        var heals = new List<UnityEngine.Object>();
        foreach (var hp in Find<HealthPickup>(scene)) heals.Add(hp);
        SetArray(so, "healthPickups", heals);
        var coins = new List<UnityEngine.Object>();
        foreach (var c in Find<CoinPickup>(scene)) coins.Add(c);
        SetArray(so, "coinPickups", coins);
        var timers = Find<GameTimer>(scene);
        SetOne(so, "timer", timers.Count > 0 ? timers[0] : null);
        var scores = Find<ScoreDisplay>(scene);
        SetOne(so, "scoreDisplay", scores.Count > 0 ? scores[0] : null);
        var tds = Find<TimerDisplay>(scene);
        SetOne(so, "timerDisplay", tds.Count > 0 ? tds[0] : null);
        if (tds.Count > 1) L("  TimerDisplay count " + tds.Count + ", only the first goes to the bootstrap: " + PathOf(tds[0].transform));
        so.ApplyModifiedPropertiesWithoutUndo();

        L("summary of gameplay objects:");
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                var sr = t.GetComponent<SpriteRenderer>();
                bool game = sr != null || t.GetComponent<ChaserEnemy>() != null || t.GetComponent<DamageZone>() != null || t.GetComponent<CoinPickup>() != null || t.GetComponent<HealthPickup>() != null;
                if (!game || t.parent != null && t.parent.GetComponent<SpriteRenderer>() != null) continue;
                string line = "  " + PathOf(t) + " pos " + V3(t.position);
                if (sr != null) line += " sprite " + (sr.sprite == null ? "none" : sr.sprite.name) + " color " + ColorUtility.ToHtmlStringRGBA(sr.color);
                var ce = t.GetComponent<ChaserEnemy>();
                if (ce != null) { var p = new SerializedObject(ce).FindProperty("target"); line += " target " + (p == null || p.objectReferenceValue == null ? "none" : p.objectReferenceValue.name); }
                var dz = t.GetComponent<DamageZone>();
                if (dz != null) { var p = new SerializedObject(dz).FindProperty("settings"); line += " settings " + (p == null || p.objectReferenceValue == null ? "none" : p.objectReferenceValue.name); }
                var cp = t.GetComponent<CoinPickup>();
                if (cp != null) { var p = new SerializedObject(cp).FindProperty("collectAllObjective"); line += " objective " + (p == null || p.objectReferenceValue == null ? "none" : ((Component)p.objectReferenceValue).gameObject.name); }
                L(line);
            }

        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        L("saved " + saved);
        foreach (var rel in new[] { ScenePath, ScenePath + ".meta" })
        {
            string dst = Path.Combine(Mine, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            File.Copy(Path.Combine(Directory.GetCurrentDirectory(), rel), dst, true);
            L("copied back " + rel);
        }
    }
}
