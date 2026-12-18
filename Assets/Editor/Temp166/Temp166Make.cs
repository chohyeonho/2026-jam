// temp: 주문 166 2단계 값 에셋과 플레이어 프리팹을 만드는 일회용 스크립트. 끝에 지운다.
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
static class Temp166Make
{
    const string Clone = "C:/Users/robor/Documents/GitHub/DJ/tmp/clones/Game-Side-Mobile";
    const string Mine = "C:/Users/robor/orca/workspaces/before-2026-jam/consumer-worker-182655-4";
    const string Report = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/166b_make.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static string root;

    static Temp166Make()
    {
        EditorApplication.delayCall += Run;
    }

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        Folder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static void CopyBack(string rel)
    {
        foreach (var f in new[] { rel, rel + ".meta" })
        {
            string src = root + "/" + f, dst = Mine + "/" + f;
            if (!File.Exists(src)) { sb.AppendLine("missing " + f); continue; }
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            if (!File.Exists(dst)) { File.Copy(src, dst); sb.AppendLine("copied " + f); }
        }
        string dir = Path.GetDirectoryName(rel).Replace('\\', '/');
        while (dir.Length > "Assets".Length)
        {
            string src = root + "/" + dir + ".meta", dst = Mine + "/" + dir + ".meta";
            if (File.Exists(src) && !File.Exists(dst)) { File.Copy(src, dst); sb.AppendLine("copied " + dir + ".meta"); }
            dir = Path.GetDirectoryName(dir).Replace('\\', '/');
        }
        sb.AppendLine("guid " + rel + " " + AssetDatabase.AssetPathToGUID(rel));
    }

    static void Link(UnityEngine.Object target, UnityEngine.Object value)
    {
        var so = new SerializedObject(target);
        var p = so.GetIterator();
        bool done = false;
        while (p.NextVisible(true))
        {
            if (p.propertyType == SerializedPropertyType.ObjectReference && p.type.Contains(value.GetType().Name))
            {
                p.objectReferenceValue = value; done = true;
                sb.AppendLine("linked " + target.GetType().Name + "." + p.name + " = " + value.name);
            }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        if (!done) sb.AppendLine("no field for " + value.GetType().Name + " on " + target.GetType().Name);
    }

    static void Run()
    {
        const string prefabPath = "Assets/Prefabs/Player/Player.prefab";
        root = Path.GetDirectoryName(Application.dataPath).Replace('\\', '/');
        try
        {
            if (File.Exists(root + "/" + prefabPath)) { sb.AppendLine("prefab exists, nothing made"); }
            else
            {
                Folder("Assets/ScriptableObjects/Player");
                Folder("Assets/Prefabs/Player");
                Folder("Assets/Art/Samples/SideScroll");

                // 원본 Player.prefab:139-149, 162의 값. 클래스 기본값과 같지만 칸마다 적어 둔다.
                var move = ScriptableObject.CreateInstance<PlayerMoveSettings>();
                move.speed = 10f; move.jumpForce = 14f; move.maxJumpCount = 2;
                move.groundCheckDistance = 1.32f; move.wallCheckDistance = 0.65f; move.groundLayer = 8;
                move.coyoteTime = 0.15f; move.jumpBufferTime = 0.2f;
                move.wallLinearDamping = 8f; move.wallJumpSideSpeed = 6f; move.wallJumpLockTime = 0.7f;
                AssetDatabase.CreateAsset(move, "Assets/ScriptableObjects/Player/PlayerMoveSettings.asset");
                var health = ScriptableObject.CreateInstance<PlayerHealthSettings>();
                health.health = 3; health.hitKnockbackSpeed = 4f; health.hitStunTime = 0.3f; health.blinkInterval = 0.1f; health.blinkCount = 5;
                AssetDatabase.CreateAsset(health, "Assets/ScriptableObjects/Player/PlayerHealthSettings.asset");

                // 원본 CapsuleCollider2D의 m_Material(guid 2652ca7c...)을 GUID 그대로 들인다.
                string matRel = null;
                foreach (var m in Directory.GetFiles(Clone + "/Assets", "*.meta", SearchOption.AllDirectories))
                {
                    if (!File.ReadAllText(m).Contains("guid: 2652ca7cc89978940bb14de65430fd00")) continue;
                    string asset = m.Substring(0, m.Length - 5);
                    matRel = "Assets/Prefabs/Player/" + Path.GetFileName(asset);
                    File.Copy(asset, root + "/" + matRel); File.Copy(m, root + "/" + matRel + ".meta");
                    sb.AppendLine("material from " + asset);
                }
                AssetDatabase.Refresh();

                // 임시 단색: 32x32 흰 그림, 32 PPU(1유닛), Point.
                const string pngRel = "Assets/Art/Samples/SideScroll/PlayerPlaceholder.png";
                var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                var px = new Color32[32 * 32];
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
                tex.SetPixels32(px); tex.Apply();
                File.WriteAllBytes(root + "/" + pngRel, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(pngRel);
                var ti = (TextureImporter)AssetImporter.GetAtPath(pngRel);
                ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 32; ti.filterMode = FilterMode.Point; ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(pngRel);

                var go = new GameObject("Player");
                go.tag = "Player"; go.layer = 7; // 원본 Player.prefab:19-21
                go.transform.localScale = new Vector3(2.5f, 2.5f, 0.46593803f); // 원본 Player.prefab:36
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite; sr.color = new Color(0.25f, 0.65f, 1f, 1f);
                if (SortingLayer.NameToID("Characters") != 0) sr.sortingLayerName = "Characters";
                var rb = go.AddComponent<Rigidbody2D>(); // 원본 Player.prefab:108-126
                rb.bodyType = RigidbodyType2D.Dynamic; rb.simulated = true; rb.useFullKinematicContacts = false; rb.useAutoMass = false;
                rb.mass = 8f; rb.linearDamping = 0f; rb.angularDamping = 0.05f; rb.gravityScale = 3f;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate; rb.sleepMode = RigidbodySleepMode2D.StartAwake;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                var col = go.AddComponent<CapsuleCollider2D>(); // 원본 Player.prefab:206-234
                col.density = 1f; col.isTrigger = false; col.usedByEffector = false;
                col.offset = new Vector2(0.0017748118f, -0.12725587f); col.size = new Vector2(0.39661703f, 0.6852383f);
                col.direction = CapsuleDirection2D.Vertical;
                if (matRel != null) col.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(matRel);
                var pm = go.AddComponent<PlayerMovement>();
                var hm = go.AddComponent<PlayerHealthManager>();
                Link(pm, move); Link(hm, health);
                PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
                UnityEngine.Object.DestroyImmediate(go);
                AssetDatabase.SaveAssets();
                sb.AppendLine("sorting " + sr.sortingLayerName + " layer7 " + LayerMask.LayerToName(7) + " layer3 " + LayerMask.LayerToName(3));

                CopyBack("Assets/ScriptableObjects/Player/PlayerMoveSettings.asset");
                CopyBack("Assets/ScriptableObjects/Player/PlayerHealthSettings.asset");
                if (matRel != null) CopyBack(matRel);
                CopyBack(pngRel);
                CopyBack(prefabPath);
            }
        }
        catch (Exception e) { sb.AppendLine("error " + e); }
        File.WriteAllText(Report, sb.ToString());
    }
}
