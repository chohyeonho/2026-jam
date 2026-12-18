// 임시: 주문 252, 털공 고양이 들이기. t252a 가지에만 두고 develop에 합치지 않는다.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class HairyCatImport252
{
    const string OrderDir = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1";
    const string Marker = OrderDir + @"\252a.marker";
    const string LogPath = OrderDir + @"\252a_make.txt";
    const string ZipPath = @"C:\Users\robor\Documents\GitHub\DJ\tmp\attachments\223949_5b7b9f48-0959-47b8-b93f-faf8b02ea4c7.zip";
    const string CatDir = OrderDir + @"\252_cat";
    const string MyWorktree = @"C:\Users\robor\orca\workspaces\before-2026-jam\consumer-worker-224135-22";
    const string CloneDir = @"C:\Users\robor\Documents\GitHub\DJ\tmp\clones\UnityMeshSimplifier";
    const string ModelDir = "Assets/Art/Models/HairyCat";
    const string SourceDir = "Assets/Temp252/Source";
    const string TexDir = "Assets/Temp252/Source/Textures";
    const string ScenePath = "Assets/Scenes/HairyCatSandbox.unity";
    const int Target = 17000;
    const int Limit = 18000;

    static bool started;
    static readonly List<string> createdFolders = new List<string>();

    const string PyScript = @"import bpy, sys, traceback
SRC = r'__SRC__'
OUT = r'__OUT__'
TARGET = __TARGET__
try:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=SRC)
    objs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    before = 0
    for o in objs:
        o.data.calc_loop_triangles()
        before += len(o.data.loop_triangles)
    print('T252 meshes', len(objs), 'before', before)
    for img in bpy.data.images:
        print('T252 image', img.name, img.size[0], img.size[1], 'packed', img.packed_file is not None)
    ratio = min(1.0, TARGET / max(1, before))
    for o in objs:
        m = o.modifiers.new('T252Decimate', 'DECIMATE')
        m.decimate_type = 'COLLAPSE'
        m.ratio = ratio
        m.use_collapse_triangulate = True
    dg = bpy.context.evaluated_depsgraph_get()
    after = 0
    for o in objs:
        oe = o.evaluated_get(dg)
        me = oe.to_mesh()
        me.calc_loop_triangles()
        after += len(me.loop_triangles)
        oe.to_mesh_clear()
    print('T252 ratio', ratio, 'after', after)
    bpy.ops.export_scene.fbx(filepath=OUT, use_mesh_modifiers=True, path_mode='COPY', embed_textures=True, bake_anim=False, add_leaf_bones=False)
    print('T252 exported', OUT)
except Exception:
    traceback.print_exc()
    sys.exit(1)
";

    static HairyCatImport252()
    {
        if (File.Exists(Marker)) return;
        EditorApplication.delayCall += TryStart;
        EditorApplication.update += TryStart;
    }

    static void TryStart()
    {
        if (started) { EditorApplication.update -= TryStart; return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        started = true;
        EditorApplication.update -= TryStart;
        if (File.Exists(Marker)) return;
        try
        {
            Directory.CreateDirectory(OrderDir);
            File.WriteAllText(Marker, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        }
        catch (Exception e) { Debug.LogException(e); return; }
        Log("START project " + Root() + " unity " + Application.unityVersion);
        try { Run(); }
        catch (Exception e) { Log("FAILED outside a step: " + e); }
    }

    static string Root() { return Path.GetDirectoryName(Application.dataPath); }
    static string Full(string asset) { return Path.Combine(Root(), asset.Replace('/', '\\')); }

    static void Log(string msg)
    {
        string line = DateTime.Now.ToString("HH:mm:ss") + " " + msg;
        Debug.Log("[252] " + line);
        try { File.AppendAllText(LogPath, line + "\n"); } catch { }
    }

    static bool Step(string name, Func<bool> body)
    {
        Log("step " + name + " begins");
        try
        {
            bool ok = body();
            Log("step " + name + (ok ? " ok" : " stopped"));
            return ok;
        }
        catch (Exception e)
        {
            Log("step " + name + " FAILED: " + e);
            return false;
        }
    }

    static string fbxPath;
    static readonly List<string> zipImages = new List<string>();
    static string blender;
    static bool blenderOk;
    static string lowFbx;
    static string srcAsset;
    static Mesh lowMesh;
    static string baseTex, normalTex, roughTex, metalTex;
    static Material material;
    static GameObject prefab;
    static Camera sceneCamera;
    static readonly List<string> copiedRel = new List<string>();

    static void Run()
    {
        if (!Step("a unzip", Unzip)) { Finish(false); return; }
        Step("b0 simplifier sources", CopySimplifierSources);
        if (!Step("b blender", FindAndRunBlender)) { Finish(false); return; }
        if (!Step("c mesh", MakeMesh)) { Cleanup(); Finish(false); return; }
        if (!Step("d textures", MakeTextures)) { Cleanup(); Finish(false); return; }
        if (!Step("e material", MakeMaterial)) { Cleanup(); Finish(false); return; }
        if (!Step("f prefab", MakePrefab)) { Cleanup(); Finish(false); return; }
        if (!Step("g scene", MakeScene)) { Cleanup(); Finish(false); return; }
        Step("h render", RenderShot);
        Step("g2 leave scene", LeaveScene);
        bool copied = Step("i copy", CopyOut);
        Cleanup();
        Finish(copied);
    }

    static void Finish(bool ok)
    {
        Log(ok ? "DONE" : "DONE with failure");
    }

    static bool Unzip()
    {
        Directory.CreateDirectory(CatDir);
        string catFull = Path.GetFullPath(CatDir) + "\\";
        using (var fs = File.OpenRead(ZipPath))
        using (var za = new ZipArchive(fs, ZipArchiveMode.Read))
        {
            foreach (var e in za.Entries)
            {
                Log("zip entry " + e.FullName + " " + e.Length + " bytes");
                if (string.IsNullOrEmpty(e.Name)) continue;
                string dest = Path.GetFullPath(Path.Combine(CatDir, e.FullName.Replace('/', '\\')));
                if (!dest.StartsWith(catFull, StringComparison.OrdinalIgnoreCase)) { Log("  outside the folder, skipped"); continue; }
                if (File.Exists(dest) && new FileInfo(dest).Length == e.Length) Log("  already there, skipped");
                else
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    using (var s = e.Open())
                    using (var o = File.Create(dest)) s.CopyTo(o);
                    Log("  extracted to " + dest);
                }
                string ext = Path.GetExtension(dest).ToLowerInvariant();
                if (ext == ".fbx" && fbxPath == null) fbxPath = dest;
                if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".tga") zipImages.Add(dest);
            }
        }
        Log("fbx " + (fbxPath ?? "none") + ", separate images " + zipImages.Count);
        return fbxPath != null;
    }

    static bool CopySimplifierSources()
    {
        string runtime = Path.Combine(CloneDir, "Runtime");
        string dest = Path.Combine(MyWorktree, @"Assets\Temp252\UnityMeshSimplifier");
        if (!Directory.Exists(runtime)) { Log("no clone runtime at " + runtime); return false; }
        foreach (var f in Directory.GetFiles(runtime, "*", SearchOption.AllDirectories))
        {
            string lower = f.ToLowerInvariant();
            if (lower.EndsWith(".asmdef") || lower.EndsWith(".asmdef.meta")) { Log("  skipped " + f); continue; }
            string rel = f.Substring(runtime.Length).TrimStart('\\');
            string to = Path.Combine(dest, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            File.Copy(f, to, true);
            Log("  copied Runtime\\" + rel + " " + new FileInfo(to).Length + " bytes");
        }
        string folderMeta = Path.Combine(CloneDir, "Runtime.meta");
        if (File.Exists(folderMeta)) { File.Copy(folderMeta, dest + ".meta", true); Log("  copied Runtime.meta as UnityMeshSimplifier.meta"); }
        foreach (var f in Directory.GetFiles(CloneDir, "LICENSE*"))
        {
            string to = Path.Combine(dest, Path.GetFileName(f));
            File.Copy(f, to, true);
            Log("  copied " + Path.GetFileName(f) + " " + new FileInfo(to).Length + " bytes");
        }
        return true;
    }

    static bool FindAndRunBlender()
    {
        var candidates = new List<string>();
        string bf = @"C:\Program Files\Blender Foundation";
        if (Directory.Exists(bf))
            foreach (var d in Directory.GetDirectories(bf).OrderByDescending(x => x)) candidates.Add(Path.Combine(d, "blender.exe"));
        else Log("no folder " + bf);
        foreach (var part in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
        {
            if (string.IsNullOrWhiteSpace(part)) continue;
            try { candidates.Add(Path.Combine(part.Trim().Trim('"'), "blender.exe")); } catch { }
        }
        foreach (var c in candidates)
        {
            if (File.Exists(c)) { Log("blender found: " + c); if (blender == null) blender = c; }
        }
        if (blender == null) { Log("blender not found in Blender Foundation folders nor PATH (" + candidates.Count + " places looked)"); return true; }

        lowFbx = Path.Combine(CatDir, "HairyCat_low.fbx");
        string py = Path.Combine(CatDir, "decimate252.py");
        File.WriteAllText(py, PyScript.Replace("__SRC__", fbxPath.Replace('\\', '/')).Replace("__OUT__", lowFbx.Replace('\\', '/')).Replace("__TARGET__", Target.ToString()));
        var psi = new ProcessStartInfo(blender, "-b --factory-startup --python-exit-code 1 --python \"" + py + "\"")
        {
            UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true
        };
        var sb = new StringBuilder();
        var p = new Process { StartInfo = psi };
        p.OutputDataReceived += (s, e) => { if (e.Data != null) lock (sb) sb.AppendLine(e.Data); };
        p.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (sb) sb.AppendLine(e.Data); };
        var sw = Stopwatch.StartNew();
        p.Start();
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();
        if (!p.WaitForExit(30 * 60 * 1000)) { try { p.Kill(); } catch { } Log("blender timed out"); }
        p.WaitForExit();
        string output;
        lock (sb) output = sb.ToString();
        File.WriteAllText(Path.Combine(CatDir, "blender_out.txt"), output);
        foreach (var line in output.Split('\n')) if (line.Contains("T252") || line.Contains("Error") || line.Contains("Traceback")) Log("  blender: " + line.TrimEnd());
        Log("blender exit " + p.ExitCode + " after " + sw.Elapsed.TotalSeconds.ToString("0") + " s");
        blenderOk = p.ExitCode == 0 && File.Exists(lowFbx);
        if (blenderOk) Log("low fbx " + lowFbx + " " + new FileInfo(lowFbx).Length + " bytes");
        else Log("blender path failed, going on with UnityMeshSimplifier");
        return true;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        if (Directory.Exists(Full(path))) { AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport); return; }
        int i = path.LastIndexOf('/');
        string parent = path.Substring(0, i);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, path.Substring(i + 1));
        createdFolders.Add(path);
        Log("made folder " + path);
    }

    static long TriCount(Mesh m)
    {
        long n = 0;
        for (int s = 0; s < m.subMeshCount; s++) n += m.GetIndexCount(s) / 3;
        return n;
    }

    static Type FindType(string name)
    {
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
        {
            var t = a.GetType(name);
            if (t != null) return t;
        }
        return null;
    }

    static bool MakeMesh()
    {
        EnsureFolder(SourceDir);
        string from = blenderOk ? lowFbx : fbxPath;
        srcAsset = SourceDir + (blenderOk ? "/cat_low.fbx" : "/cat.fbx");
        File.Copy(from, Full(srcAsset), true);
        Log("copied " + from + " to " + srcAsset);
        var sw = Stopwatch.StartNew();
        AssetDatabase.ImportAsset(srcAsset, ImportAssetOptions.ForceSynchronousImport);
        var mi = (ModelImporter)AssetImporter.GetAtPath(srcAsset);
        mi.isReadable = true;
        mi.indexFormat = ModelImporterIndexFormat.UInt32;
        mi.importAnimation = false;
        mi.animationType = ModelImporterAnimationType.None;
        mi.importBlendShapes = false;
        mi.importCameras = false;
        mi.importLights = false;
        mi.SaveAndReimport();
        Log("imported " + srcAsset + " in " + sw.Elapsed.TotalSeconds.ToString("0") + " s");

        var go = AssetDatabase.LoadAssetAtPath<GameObject>(srcAsset);
        if (go == null) { Log("no model object in " + srcAsset); return false; }
        var inst = (GameObject)Object.Instantiate(go);
        var parts = new List<CombineInstance>();
        long before = 0;
        try
        {
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true)) AddParts(parts, mf.sharedMesh, mf.transform, ref before);
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true)) AddParts(parts, smr.sharedMesh, smr.transform, ref before);
        }
        finally { Object.DestroyImmediate(inst); }
        Log("meshes parts " + parts.Count + ", triangles before " + before);
        if (parts.Count == 0) return false;
        var combined = new Mesh { indexFormat = IndexFormat.UInt32, name = "HairyCat_Combined" };
        combined.CombineMeshes(parts.ToArray(), true, true);
        combined.RecalculateBounds();
        var b = combined.bounds;
        var offset = new Vector3(-b.center.x, -b.min.y, -b.center.z);
        var verts = combined.vertices;
        for (int i = 0; i < verts.Length; i++) verts[i] += offset;
        combined.vertices = verts;
        combined.RecalculateBounds();
        Log("combined vertices " + verts.Length + ", triangles " + TriCount(combined) + ", bounds size " + combined.bounds.size.ToString("F3"));

        Mesh result = combined;
        long tris = TriCount(combined);
        if (tris > Limit)
        {
            var t = FindType("UnityMeshSimplifier.MeshSimplifier");
            if (t == null) { Log("UnityMeshSimplifier.MeshSimplifier type missing: commit the copied sources and run again"); return false; }
            float quality = Target / (float)tris;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                sw = Stopwatch.StartNew();
                object s = Activator.CreateInstance(t);
                var init = t.GetMethods().First(m => m.Name == "Initialize" && m.GetParameters().Length >= 1 && m.GetParameters()[0].ParameterType == typeof(Mesh));
                var ps = init.GetParameters();
                var args = new object[ps.Length];
                args[0] = combined;
                for (int i = 1; i < ps.Length; i++) args[i] = ps[i].HasDefaultValue ? ps[i].DefaultValue : (ps[i].ParameterType == typeof(bool) ? (object)true : null);
                init.Invoke(s, args);
                t.GetMethod("SimplifyMesh", new[] { typeof(float) }).Invoke(s, new object[] { quality });
                result = (Mesh)t.GetMethod("ToMesh", Type.EmptyTypes).Invoke(s, null);
                long after = TriCount(result);
                Log("UnityMeshSimplifier quality " + quality.ToString("0.000000") + " gave triangles " + after + " in " + sw.Elapsed.TotalSeconds.ToString("0") + " s");
                if (after <= Limit) break;
                quality *= 0.9f * Limit / after;
            }
        }
        else Log("no Unity-side simplify needed");
        if (TriCount(result) > Limit) { Log("still over " + Limit); return false; }
        result.name = "HairyCat_Mesh";
        if (result.normals == null || result.normals.Length == 0) result.RecalculateNormals();
        if (result.uv != null && result.uv.Length > 0) result.RecalculateTangents();
        result.RecalculateBounds();
        EnsureFolder(ModelDir);
        AssetDatabase.CreateAsset(result, ModelDir + "/HairyCat_Mesh.asset");
        AssetDatabase.SaveAssets();
        lowMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ModelDir + "/HairyCat_Mesh.asset");
        Log("mesh asset: vertices " + lowMesh.vertexCount + ", triangles after " + TriCount(lowMesh) + ", index " + lowMesh.indexFormat + ", bounds " + lowMesh.bounds.size.ToString("F3"));
        return true;
    }

    static void AddParts(List<CombineInstance> parts, Mesh m, Transform t, ref long tris)
    {
        if (m == null) return;
        tris += TriCount(m);
        Log("  mesh " + m.name + " vertices " + m.vertexCount + " triangles " + TriCount(m) + " submeshes " + m.subMeshCount);
        for (int s = 0; s < m.subMeshCount; s++) parts.Add(new CombineInstance { mesh = m, subMeshIndex = s, transform = t.localToWorldMatrix });
    }

    static List<string> ExtractFrom(string modelAsset)
    {
        EnsureFolder(TexDir);
        var mi = (ModelImporter)AssetImporter.GetAtPath(modelAsset);
        bool ok = mi.ExtractTextures(TexDir);
        Log("ExtractTextures from " + modelAsset + ": " + ok);
        var list = new List<string>();
        foreach (var f in Directory.GetFiles(Full(TexDir)))
        {
            if (f.EndsWith(".meta")) continue;
            string asset = TexDir + "/" + Path.GetFileName(f);
            AssetDatabase.ImportAsset(asset, ImportAssetOptions.ForceSynchronousImport);
            list.Add(asset);
        }
        return list;
    }

    static bool MakeTextures()
    {
        var images = new List<string>();
        if (zipImages.Count > 0)
        {
            EnsureFolder(TexDir);
            foreach (var z in zipImages)
            {
                string asset = TexDir + "/" + Path.GetFileName(z);
                File.Copy(z, Full(asset), true);
                AssetDatabase.ImportAsset(asset, ImportAssetOptions.ForceSynchronousImport);
                images.Add(asset);
            }
            Log("using separate images from the zip: " + images.Count);
        }
        else
        {
            images = ExtractFrom(srcAsset);
            if (images.Count == 0 && blenderOk)
            {
                Log("no texture in the low fbx, extracting from the original");
                string orig = SourceDir + "/cat.fbx";
                File.Copy(fbxPath, Full(orig), true);
                AssetDatabase.ImportAsset(orig, ImportAssetOptions.ForceSynchronousImport);
                images = ExtractFrom(orig);
            }
        }
        string keep = Path.Combine(CatDir, "textures");
        Directory.CreateDirectory(keep);
        foreach (var img in images)
        {
            var fi = new FileInfo(Full(img));
            File.Copy(fi.FullName, Path.Combine(keep, fi.Name), true);
            Log("texture source " + img + " " + fi.Length + " bytes");
        }
        foreach (var img in images)
        {
            string n = Path.GetFileNameWithoutExtension(img).ToLowerInvariant();
            if (n.Contains("normal") || n.Contains("nrm") || n.EndsWith("_n")) { if (normalTex == null) normalTex = img; }
            else if (n.Contains("rough")) { if (roughTex == null) roughTex = img; }
            else if (n.Contains("metal")) { if (metalTex == null) metalTex = img; }
            else if (baseTex == null || n.Contains("base") || n.Contains("albedo") || n.Contains("diffuse")) baseTex = img;
        }
        Log("base " + (baseTex ?? "none") + ", normal " + (normalTex ?? "none") + ", rough " + (roughTex ?? "none") + ", metal " + (metalTex ?? "none"));
        EnsureFolder(ModelDir);
        if (baseTex != null) baseTex = Resize(baseTex, ModelDir + "/HairyCat_BaseColor.png", false, false);
        if (normalTex != null) normalTex = Resize(normalTex, ModelDir + "/HairyCat_Normal.png", true, true);
        if (roughTex != null) roughTex = Resize(roughTex, ModelDir + "/HairyCat_Roughness.png", true, false);
        if (metalTex != null) metalTex = Resize(metalTex, ModelDir + "/HairyCat_Metallic.png", true, false);
        if (baseTex == null) Log("no base color texture found; the material stays plain");
        return true;
    }

    static string Resize(string src, string dst, bool linear, bool normal)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(src);
        ti.textureType = TextureImporterType.Default;
        ti.sRGBTexture = !linear;
        ti.maxTextureSize = 16384;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.isReadable = true;
        ti.SaveAndReimport();
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(src);
        int w = tex.width, h = tex.height;
        float sc = Mathf.Min(1f, 2048f / Mathf.Max(w, h));
        int nw = Mathf.Max(1, Mathf.RoundToInt(w * sc)), nh = Mathf.Max(1, Mathf.RoundToInt(h * sc));
        var rt = RenderTexture.GetTemporary(nw, nh, 0, RenderTextureFormat.ARGB32, linear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
        Graphics.Blit(tex, rt);
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var outTex = new Texture2D(nw, nh, TextureFormat.RGBA32, false, linear);
        outTex.ReadPixels(new Rect(0, 0, nw, nh), 0, 0);
        outTex.Apply();
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);
        File.WriteAllBytes(Full(dst), outTex.EncodeToPNG());
        Object.DestroyImmediate(outTex);
        AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceSynchronousImport);
        var di = (TextureImporter)AssetImporter.GetAtPath(dst);
        di.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        di.sRGBTexture = !linear;
        di.maxTextureSize = 2048;
        di.SaveAndReimport();
        Log("texture " + src + " " + w + "x" + h + " (" + new FileInfo(Full(src)).Length + " bytes) -> " + dst + " " + nw + "x" + nh + " (" + new FileInfo(Full(dst)).Length + " bytes)");
        return dst;
    }

    static bool MakeMaterial()
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) { Log("URP Lit shader not found; stopping"); return false; }
        var mat = new Material(sh) { name = "HairyCat" };
        mat.SetColor("_BaseColor", Color.white);
        if (baseTex != null) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(baseTex); mat.SetTexture("_BaseMap", t); mat.mainTexture = t; }
        if (normalTex != null) { mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalTex)); mat.EnableKeyword("_NORMALMAP"); }
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Smoothness", 0.15f);
        AssetDatabase.CreateAsset(mat, ModelDir + "/HairyCat.mat");
        AssetDatabase.SaveAssets();
        material = AssetDatabase.LoadAssetAtPath<Material>(ModelDir + "/HairyCat.mat");
        Log("material " + ModelDir + "/HairyCat.mat shader " + sh.name);
        return true;
    }

    static bool MakePrefab()
    {
        var go = new GameObject("HairyCat");
        try
        {
            go.transform.position = Vector3.zero;
            go.AddComponent<MeshFilter>().sharedMesh = lowMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            prefab = PrefabUtility.SaveAsPrefabAsset(go, ModelDir + "/HairyCat.prefab");
        }
        finally { Object.DestroyImmediate(go); }
        Log("prefab " + (prefab != null ? ModelDir + "/HairyCat.prefab" : "not saved") + ", mesh bounds min y " + lowMesh.bounds.min.y.ToString("F4"));
        return prefab != null;
    }

    static bool MakeScene()
    {
        EnsureFolder("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.5f);
        var b = lowMesh.bounds;
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = false;
        cam.fieldOfView = 35f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.62f, 0.66f, 0.72f);
        float radius = Mathf.Max(0.001f, b.extents.magnitude);
        float dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f;
        camGo.transform.position = b.center + new Vector3(0f, 0.45f, 1f).normalized * dist;
        camGo.transform.LookAt(b.center);
        cam.nearClipPlane = Mathf.Max(0.001f, dist * 0.01f);
        cam.farClipPlane = dist * 10f;
        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        light.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(50f, 150f, 0f);
        var cat = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        cat.transform.position = Vector3.zero;
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        sceneCamera = cam;
        Log("scene " + ScenePath + " saved " + saved + ", camera at " + camGo.transform.position.ToString("F3") + " looking at " + b.center.ToString("F3"));
        return saved;
    }

    static bool RenderShot()
    {
        RenderTo(sceneCamera, Path.Combine(CatDir, "HairyCatSandbox_render.png"));
        var t = sceneCamera.transform;
        var center = lowMesh.bounds.center;
        var pos = t.position;
        t.position = new Vector3(pos.x, pos.y, 2f * center.z - pos.z);
        t.LookAt(center);
        RenderTo(sceneCamera, Path.Combine(CatDir, "HairyCatSandbox_render_back.png"));
        return true;
    }

    static void RenderTo(Camera cam, string file)
    {
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt;
        cam.Render();
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        cam.targetTexture = null;
        File.WriteAllBytes(file, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);
        Log("render " + file + " " + new FileInfo(file).Length + " bytes");
    }

    static bool LeaveScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        return true;
    }

    static bool CopyOut()
    {
        AssetDatabase.SaveAssets();
        var rels = new List<string>();
        foreach (var f in Directory.GetFiles(Full(ModelDir), "*", SearchOption.AllDirectories))
            rels.Add(f.Substring(Root().Length + 1));
        rels.Add(Full(ModelDir + ".meta").Substring(Root().Length + 1));
        foreach (var folder in createdFolders)
            if (folder != ModelDir && !folder.StartsWith("Assets/Temp252")) rels.Add(Full(folder + ".meta").Substring(Root().Length + 1));
        rels.Add(Full(ScenePath).Substring(Root().Length + 1));
        rels.Add(Full(ScenePath + ".meta").Substring(Root().Length + 1));
        foreach (var rel in rels.Distinct())
        {
            string from = Path.Combine(Root(), rel);
            if (!File.Exists(from)) { Log("missing " + rel); continue; }
            string to = Path.Combine(MyWorktree, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            File.Copy(from, to, true);
            copiedRel.Add(rel);
            Log("copied " + rel + " " + new FileInfo(to).Length + " bytes");
        }
        return copiedRel.Count > 0;
    }

    static void Cleanup()
    {
        try
        {
            foreach (var a in new[] { ScenePath, ModelDir, SourceDir })
                Log("delete " + a + ": " + AssetDatabase.DeleteAsset(a));
            for (int i = createdFolders.Count - 1; i >= 0; i--)
            {
                string f = createdFolders[i];
                if (AssetDatabase.IsValidFolder(f) && Directory.GetFileSystemEntries(Full(f)).Length == 0)
                    Log("delete folder " + f + ": " + AssetDatabase.DeleteAsset(f));
            }
        }
        catch (Exception e) { Log("cleanup FAILED: " + e); }
    }
}
