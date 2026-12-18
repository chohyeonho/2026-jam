// temp: order 208 step 2 scene builder. Runs once in the check editor, copies what it made into Mine, then is removed.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using Unity.Cinemachine;
using Unity.Cinemachine.Samples;

[InitializeOnLoad]
static class Temp208cScene
{
    const string Mine = @"C:\Users\robor\orca\workspaces\before-2026-jam\consumer-worker-192606-25";
    const string Report = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\208c_scene.txt";
    const string Marker = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\208c_scene.marker";
    const string ScenePath = "Assets/Scenes/Samples/ThirdPerson3D.unity";
    const string ArtDir = "Assets/Art/Samples/ThirdPerson3D";
    const string ActionsPath = "Assets/InputSystem_Actions.inputactions";
    const string PlayerPrefab = "Assets/Samples/Cinemachine3D/Shared Assets/Prefabs/Player.prefab";
    const string CameronTex = "Assets/Samples/Cinemachine3D/Shared Assets/Textures/Cameron_Material_Base_Color.png";
    const string CameronMat = "Assets/Samples/Cinemachine3D/Shared Assets/Materials/Cameron_Material.mat";

    static readonly List<string> Made = new();
    static readonly StringBuilder Log = new();

    static Temp208cScene()
    {
        if (File.Exists(Marker)) return;
        EditorApplication.delayCall += Run;
    }

    static void Run()
    {
        if (File.Exists(Marker)) return;
        File.WriteAllText(Marker, DateTime.Now.ToString("s"));
        try { Build(); }
        catch (Exception e) { Log.AppendLine("EXCEPTION: " + e); }
        try { CopyBack(); }
        catch (Exception e) { Log.AppendLine("COPY EXCEPTION: " + e); }
        File.WriteAllText(Report, Log.ToString());
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        Made.Add(path + ".meta");
    }

    static Material Lit(string name, Color c)
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        var m = new Material(sh) { name = name };
        m.SetColor("_BaseColor", c);
        var p = ArtDir + "/" + name + ".mat";
        AssetDatabase.CreateAsset(m, p);
        Made.Add(p); Made.Add(p + ".meta");
        return m;
    }

    static GameObject Box(string name, Vector3 pos, Vector3 size, Vector3 euler, Material m, Transform parent)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(euler);
        g.transform.localScale = size;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        var b = g.GetComponent<Renderer>().bounds;
        Log.AppendLine($"  {name}: pos {pos} size {size} rot {euler} top y {b.max.y:F3}");
        return g;
    }

    static InputActionReference Ref(string action)
    {
        var refs = AssetDatabase.LoadAllAssetsAtPath(ActionsPath).OfType<InputActionReference>().ToList();
        var r = refs.FirstOrDefault(x => x.name == "Player/" + action)
            ?? refs.FirstOrDefault(x => x.action != null && x.action.actionMap != null && x.action.actionMap.name == "Player" && x.action.name == action);
        Log.AppendLine($"  action Player/{action}: {(r != null ? r.name : "MISSING")}");
        return r;
    }

    static void Bind(CinemachineInputAxisController c, string axis, InputActionReference r, float? gain, bool enabled = true)
    {
        var ctl = c.Controllers.FirstOrDefault(x => x.Name == axis);
        if (ctl == null) { Log.AppendLine($"  axis {axis} on {c.name}: MISSING (have {string.Join(", ", c.Controllers.Select(x => x.Name))})"); return; }
        if (ctl.Input == null) ctl.Input = new CinemachineInputAxisController.Reader();
        ctl.Input.InputAction = r;
        if (gain.HasValue) ctl.Input.Gain = gain.Value;
#if ENABLE_LEGACY_INPUT_MANAGER
        ctl.Input.LegacyInput = "";
#endif
        ctl.Enabled = enabled;
        Log.AppendLine($"  axis {axis} on {c.name}: {(r != null ? r.name : "none")} gain {ctl.Input.Gain} enabled {enabled}");
    }

    static void Build()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EnsureFolder("Assets/Scenes/Samples");
        EnsureFolder(ArtDir);

        Log.AppendLine("materials (URP Lit):");
        var ground = Lit("TP3D_Ground", new Color(0.55f, 0.58f, 0.6f));
        var ramp = Lit("TP3D_Ramp", new Color(0.85f, 0.6f, 0.25f));
        var stairs = Lit("TP3D_Stairs", new Color(0.3f, 0.6f, 0.85f));
        var ledge = Lit("TP3D_Ledge", new Color(0.75f, 0.3f, 0.3f));
        var srcMat = AssetDatabase.LoadAssetAtPath<Material>(CameronMat);
        Log.AppendLine($"  Cameron_Material shader: {(srcMat != null ? srcMat.shader.name : "missing")}");
        var cam = Lit("TP3D_Cameron_URP", Color.white);
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(CameronTex);
        cam.SetTexture("_BaseMap", tex);
        EditorUtility.SetDirty(cam);
        AssetDatabase.SaveAssets();
        Log.AppendLine($"  TP3D_Cameron_URP base map: {(tex != null ? CameronTex : "MISSING")}");

        Log.AppendLine("level:");
        var level = new GameObject("Level").transform;
        Box("Ground", new Vector3(0, -0.5f, 0), new Vector3(30, 1, 30), Vector3.zero, ground, level);
        // Ramp: 30 degrees, slope length 3, from ground (z -0.598) up to the ledge top (y 1.5, z 2.0)
        float a = 30f * Mathf.Deg2Rad, t = 0.2f;
        var topMid = new Vector3(-6, 0.75f, 2f - 0.75f / Mathf.Tan(a));
        var normal = new Vector3(0, Mathf.Cos(a), -Mathf.Sin(a));
        Box("Ramp30", topMid - normal * (t / 2), new Vector3(2, t, 3f), new Vector3(-30, 0, 0), ramp, level);
        Box("LedgeBlock", new Vector3(-6, 0.75f, 4), new Vector3(4, 1.5f, 4), Vector3.zero, ledge, level);
        Log.AppendLine("  ramp angle 30 deg (Slope Limit 45), ramp rises 0 -> 1.5 onto LedgeBlock; LedgeBlock top 1.5, drop 1.5 off its +z, -x and +x edges");
        for (int i = 1; i <= 4; i++)
            Box("Step" + i, new Vector3(6, 0.1f * i, 0.2f + 0.4f * (i - 1)), new Vector3(2, 0.2f * i, 0.4f), Vector3.zero, stairs, level);
        Box("StairsLanding", new Vector3(6, 0.4f, 2.6f), new Vector3(2, 0.8f, 2), Vector3.zero, stairs, level);
        Log.AppendLine("  stairs: 4 steps, rise 0.2 each (Step Offset 0.3), depth 0.4, landing top 0.8");

        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(50, -30, 0);

        var move = Ref("Move"); var look = Ref("Look"); var jump = Ref("Jump"); var sprint = Ref("Sprint"); var attack = Ref("Attack");

        Log.AppendLine("player:");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab);
        var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        player.transform.position = new Vector3(0, 0, -6);
        var pc = player.GetComponent<CinemachineInputAxisController>();
        Bind(pc, "Move X", move, null);
        Bind(pc, "Move Z", move, null);
        Bind(pc, "Jump", jump, null);
        Bind(pc, "Sprint", sprint, null);
        PrefabUtility.RecordPrefabInstancePropertyModifications(pc);
        var cc = player.GetComponent<CharacterController>();
        var spc = player.GetComponent<SimplePlayerController>();
        Log.AppendLine($"  CharacterController slope {cc.slopeLimit} step {cc.stepOffset} height {cc.height} radius {cc.radius} center {cc.center}");
        if (spc != null) Log.AppendLine($"  SimplePlayerController speed {spc.Speed} sprint {spc.SprintSpeed} jump {spc.JumpSpeed} gravity {spc.Gravity}");
        foreach (var r in player.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] == srcMat && srcMat != null && !srcMat.shader.name.StartsWith("Universal Render Pipeline")) { mats[i] = cam; changed = true; }
            if (changed)
            {
                r.sharedMaterials = mats;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                Log.AppendLine($"  renderer {r.name}: Cameron_Material overridden in scene by TP3D_Cameron_URP");
            }
        }

        Log.AppendLine("camera:");
        var mainGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var mainCam = mainGo.AddComponent<Camera>();
        mainCam.fieldOfView = 40; mainCam.nearClipPlane = 0.1f;
        mainGo.AddComponent<AudioListener>();
        mainGo.AddComponent<CinemachineBrain>();
        mainCam.GetUniversalAdditionalCameraData().SetRenderer(0);
        mainGo.transform.position = new Vector3(0, 2, -11);

        var freeGo = new GameObject("Free Camera");
        var cm = freeGo.AddComponent<CinemachineCamera>();
        cm.Follow = player.transform;
        cm.Lens.FieldOfView = 40f;
        var orbit = freeGo.AddComponent<CinemachineOrbitalFollow>();
        orbit.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
        orbit.Radius = 5f;
        orbit.TargetOffset = new Vector3(0, 0.45f, 0);
        orbit.TrackerSettings.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.WorldSpace;
        var comp = freeGo.AddComponent<CinemachineRotationComposer>();
        comp.TargetOffset = new Vector3(0, 0.45f, 0);
        var ci = freeGo.AddComponent<CinemachineInputAxisController>();
        Bind(ci, "Look Orbit X", look, 1f);
        Bind(ci, "Look Orbit Y", look, -1f);
        Bind(ci, "Orbit Scale", null, null, false);
        Log.AppendLine($"  Free Camera: OrbitalFollow Sphere radius {orbit.Radius}, target offset y 0.45, RotationComposer, FOV {cm.Lens.FieldOfView}; character 0.91 / (2*5*tan20=3.64) = 25% of screen height");
        Log.AppendLine($"  Main Camera renderer index 0, perspective {!mainCam.orthographic}");

        var lockGo = new GameObject("Cursor Lock");
        lockGo.AddComponent<CursorLockManager>();
        var li = lockGo.AddComponent<CinemachineInputAxisController>();
        Bind(li, "CursorLock", attack, null);

        var scene = EditorSceneManager.GetActiveScene();
        bool ok = EditorSceneManager.SaveScene(scene, ScenePath);
        Made.Add(ScenePath); Made.Add(ScenePath + ".meta");
        Log.AppendLine($"scene saved: {ok} guid {AssetDatabase.AssetPathToGUID(ScenePath)}");
        Log.AppendLine("objects: " + string.Join(", ", scene.GetRootGameObjects().Select(g => g.name)));
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    static void CopyBack()
    {
        var root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        Log.AppendLine("project: " + root);
        if (string.Equals(root.TrimEnd('\\'), Mine, StringComparison.OrdinalIgnoreCase)) { Log.AppendLine("same as Mine, no copy"); return; }
        foreach (var p in Made.Distinct())
        {
            var src = Path.Combine(root, p);
            var dst = Path.Combine(Mine, p);
            if (!File.Exists(src)) { Log.AppendLine("not found: " + p); continue; }
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            File.Copy(src, dst, true);
            Log.AppendLine("copied: " + p);
        }
    }
}
