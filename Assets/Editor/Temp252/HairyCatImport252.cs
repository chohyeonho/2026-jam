// 임시: 주문 252 분할 판, 부분으로 나눈 털공 고양이 들이기. t252b 가지에만 두고 develop에 합치지 않는다.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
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
    // 모든 파트에 같은 회전(X축 ANGLE도)과 크기를 굽는다.
    const float ANGLE = -90f;
    const float BakeScale = 100f;
    const string OrderDir = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1";
    const string Marker = OrderDir + @"\252d.marker";
    const string LogPath = OrderDir + @"\252d_make.txt";
    const string SmsDir = @"C:\Users\robor\Downloads\sms";
    const string PartsDir = OrderDir + @"\252_parts";
    const string OutDir = PartsDir + @"\out";
    const string MyWorktree = @"C:\Users\robor\orca\workspaces\before-2026-jam\consumer-worker-230436-27";
    const string BlenderExe = @"C:\Program Files\Blender Foundation\Blender 5.1\blender.exe";
    const string ModelDir = "Assets/Art/Models/HairyCat";
    const string PartAssetDir = "Assets/Art/Models/HairyCat/Parts";
    const string TempDir = "Assets/Temp252/Parts";
    const string TempTexDir = "Assets/Temp252/Parts/Tex";
    const string ScenePath = "Assets/Scenes/HairyCatSandbox.unity";
    const int Target = 17000;
    const int Limit = 18000;
    const int Hard = 20000;
    const int MinFaces = 300;

    static bool started;
    static readonly List<string> createdFolders = new List<string>();

    class Part
    {
        public string name;
        public long before, blenderAfter, after;
        public int uvLayers, objects;
        public string baseSrc, normalSrc, baseAsset, normalAsset;
        public Color color = Color.white;
        public Mesh mesh;
        public bool hasUv;
        public Vector3 pivot;
        public Material mat;
    }

    static readonly List<Part> parts = new List<Part>();
    static readonly List<string> modelFiles = new List<string>();
    static readonly List<string> imageFiles = new List<string>();
    static List<string> chosen = new List<string>();
    static GameObject prefab;
    static Camera sceneCamera;
    static Bounds catBounds;
    static readonly List<string> copiedRel = new List<string>();

    const string PyScript = @"import bpy, sys, os, re, traceback
LIST = r'__LIST__'
OUTDIR = r'__OUT__'
TARGET = __TARGET__
MINF = __MINF__

def tris_of(me):
    me.calc_loop_triangles()
    return len(me.loop_triangles)

def safe(n):
    return re.sub(r'[^A-Za-z0-9_-]+', '_', n).strip('_')

def save_image(img):
    try:
        if img.packed_file is not None:
            data = bytes(img.packed_file.data)
            ext = '.png' if data[:4] == b'\x89PNG' else '.jpg'
            out = os.path.join(OUTDIR, 'tex', (safe(img.name) or 'image') + ext)
            os.makedirs(os.path.dirname(out), exist_ok=True)
            with open(out, 'wb') as fh:
                fh.write(data)
            return out
        p = bpy.path.abspath(img.filepath) if img.filepath else ''
        if p and os.path.isfile(p):
            return os.path.abspath(p)
        out = os.path.join(OUTDIR, 'tex', (safe(img.name) or 'image') + '.png')
        os.makedirs(os.path.dirname(out), exist_ok=True)
        img.filepath_raw = out
        img.file_format = 'PNG'
        img.save()
        return out
    except Exception as e:
        print('T252 image save failed', img.name, e)
        return ''

def role_of(tree, node):
    for l in tree.links:
        if l.from_node != node:
            continue
        tn = l.to_node
        if tn.type == 'BSDF_PRINCIPLED' and l.to_socket.name == 'Base Color':
            return 'base'
        if tn.type == 'NORMAL_MAP':
            return 'normal'
        if tn.type in ('MIX', 'MIX_RGB', 'GAMMA', 'HUE_SAT', 'BRIGHTCONTRAST', 'CURVE_RGB'):
            for l2 in tree.links:
                if l2.from_node == tn and l2.to_node.type == 'BSDF_PRINCIPLED' and l2.to_socket.name == 'Base Color':
                    return 'base'
    n = node.image.name.lower()
    if 'normal' in n or 'nrm' in n:
        return 'normal'
    if 'base' in n or 'albedo' in n or 'diffuse' in n or 'color' in n:
        return 'base'
    return 'other'

try:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with open(LIST, encoding='utf-8-sig') as fh:
        files = [l.strip() for l in fh if l.strip()]
    groups = []
    for f in files:
        names_before = set(o.name for o in bpy.data.objects)
        ext = os.path.splitext(f)[1].lower()
        if ext == '.fbx':
            bpy.ops.import_scene.fbx(filepath=f)
        elif ext in ('.glb', '.gltf'):
            bpy.ops.import_scene.gltf(filepath=f)
        elif ext == '.obj':
            bpy.ops.wm.obj_import(filepath=f)
        new = [o for o in bpy.data.objects if o.name not in names_before and o.type == 'MESH']
        print('T252 file', f, 'mesh objects', len(new), ', '.join(o.name for o in new))
        groups.append((f, new))
    raw = []
    if len(groups) > 1:
        for f, objs in groups:
            if objs:
                raw.append((os.path.splitext(os.path.basename(f))[0], objs))
    elif groups:
        for o in groups[0][1]:
            raw.append((o.name, [o]))
    used = set()
    parts = []
    for i, (n, objs) in enumerate(raw):
        s = safe(n) or ('Part' + str(i + 1))
        b0 = s
        k = 2
        while s.lower() in used:
            s = b0 + '_' + str(k)
            k += 1
        used.add(s.lower())
        parts.append((s, objs))
    bpy.context.view_layer.update()
    for s, objs in parts:
        for o in objs:
            if o.parent is not None:
                mw = o.matrix_world.copy()
                print('T252 unparent', o.name, 'from', o.parent.name, 'world scale', [round(v, 4) for v in mw.to_scale()])
                o.parent = None
                o.matrix_world = mw
    bpy.context.view_layer.update()
    befores = [sum(tris_of(o.data) for o in objs) for s, objs in parts]
    total = sum(befores)
    print('T252 parts', len(parts), 'total before', total)
    targets = [float(b) for b in befores]
    if total > TARGET:
        fixed = set()
        for _ in range(len(parts) + 1):
            budget = TARGET - sum(targets[i] for i in fixed)
            rest = sum(befores[i] for i in range(len(parts)) if i not in fixed)
            r = budget / max(1, rest)
            changed = False
            for i in range(len(parts)):
                if i in fixed:
                    continue
                t = befores[i] * r
                if t < MINF:
                    targets[i] = float(min(befores[i], MINF))
                    fixed.add(i)
                    changed = True
                else:
                    targets[i] = t
            if not changed:
                break
    for i, (s, objs) in enumerate(parts):
        ratio = min(1.0, targets[i] / max(1, befores[i]))
        if ratio < 1.0:
            for o in objs:
                m = o.modifiers.new('T252Decimate', 'DECIMATE')
                m.decimate_type = 'COLLAPSE'
                m.ratio = ratio
                m.use_collapse_triangulate = True
        print('T252 ratio', s, ratio)
    dg = bpy.context.evaluated_depsgraph_get()
    os.makedirs(OUTDIR, exist_ok=True)
    tsv = []
    for i, (s, objs) in enumerate(parts):
        after = 0
        for o in objs:
            oe = o.evaluated_get(dg)
            me = oe.to_mesh()
            me.calc_loop_triangles()
            after += len(me.loop_triangles)
            oe.to_mesh_clear()
        uv = min(len(o.data.uv_layers) for o in objs)
        base = ''
        normal = ''
        col = None
        for o in objs:
            for slot in o.material_slots:
                mat = slot.material
                if mat is None:
                    continue
                if col is None:
                    col = list(mat.diffuse_color)
                tree = mat.node_tree
                if tree is None:
                    continue
                for n in tree.nodes:
                    if n.type == 'BSDF_PRINCIPLED':
                        bc = n.inputs.get('Base Color')
                        if bc is not None and not bc.is_linked:
                            col = list(bc.default_value)
                for n in tree.nodes:
                    if n.type == 'TEX_IMAGE' and n.image is not None:
                        img = n.image
                        role = role_of(tree, n)
                        print('T252 image', s, mat.name, img.name, img.size[0], img.size[1], 'role', role, 'packed', img.packed_file is not None, 'file', img.filepath)
                        if role == 'base' and not base:
                            base = save_image(img)
                        elif role == 'normal' and not normal:
                            normal = save_image(img)
        if col is None:
            col = [1.0, 1.0, 1.0, 1.0]
        bpy.ops.object.select_all(action='DESELECT')
        for o in objs:
            o.select_set(True)
        bpy.context.view_layer.objects.active = objs[0]
        out = os.path.join(OUTDIR, s + '.fbx')
        bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'MESH'}, use_mesh_modifiers=True, path_mode='AUTO', embed_textures=False, bake_anim=False, add_leaf_bones=False)
        print('T252 part', s, 'objects', len(objs), 'before', befores[i], 'after', after, 'uv_layers', uv, 'base', base or '-', 'normal', normal or '-', 'color', [round(c, 4) for c in col[:4]], 'fbx', out, os.path.getsize(out))
        tsv.append('\t'.join([s, str(befores[i]), str(after), str(uv), str(len(objs)), base, normal] + [repr(float(c)) for c in col[:4]]))
    with open(os.path.join(OUTDIR, 'parts.tsv'), 'w', encoding='utf-8') as fh:
        fh.write('\n'.join(tsv) + '\n')
    print('T252 exported', len(parts))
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
    static float F(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }

    static void Log(string msg)
    {
        string line = DateTime.Now.ToString("HH:mm:ss") + " " + msg;
        Debug.Log("[252b] " + line);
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

    static void Run()
    {
        if (!Directory.Exists(SmsDir)) { Log("no folder " + SmsDir + ": nothing to import"); Finish(true); return; }
        if (!Step("a copy sms", CopySms)) { Finish(false); return; }
        if (chosen.Count == 0) { Log("no FBX, GLB or OBJ found"); Finish(false); return; }
        if (!Step("b blender", RunBlender)) { Finish(false); return; }
        if (!Step("c meshes", MakeMeshes)) { Cleanup(); Finish(false); return; }
        if (!Step("d textures", MakeTextures)) { Cleanup(); Finish(false); return; }
        if (!Step("e materials", MakeMaterials)) { Cleanup(); Finish(false); return; }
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

    static void Note(string path)
    {
        string full = Path.GetFullPath(path);
        if (full.StartsWith(Path.GetFullPath(OutDir) + "\\", StringComparison.OrdinalIgnoreCase)) return;
        string ext = Path.GetExtension(full).ToLowerInvariant();
        if (ext == ".fbx" || ext == ".glb" || ext == ".gltf" || ext == ".obj") modelFiles.Add(full);
        if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".tga" || ext == ".bmp" || ext == ".tif" || ext == ".tiff") imageFiles.Add(full);
    }

    static bool CopySms()
    {
        Directory.CreateDirectory(PartsDir);
        string src = Path.GetFullPath(SmsDir).TrimEnd('\\');
        string[] files;
        try { files = Directory.GetFiles(src, "*", SearchOption.AllDirectories); }
        catch (Exception e) { Log("cannot read " + src + ": " + e.Message); return false; }
        Log("sms files " + files.Length);
        foreach (var f in files)
        {
            string rel = f.Substring(src.Length).TrimStart('\\');
            string to = Path.Combine(PartsDir, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            long len = new FileInfo(f).Length;
            if (!(File.Exists(to) && new FileInfo(to).Length == len)) File.Copy(f, to, true);
            Log("sms file " + rel + " " + len + " bytes");
            if (to.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) Unzip(to);
            else Note(to);
        }
        string[] order = { ".fbx", ".glb", ".gltf", ".obj" };
        foreach (var ext in order)
        {
            var pick = modelFiles.Where(m => Path.GetExtension(m).ToLowerInvariant() == ext).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(m => m, StringComparer.OrdinalIgnoreCase).ToList();
            if (pick.Count == 0) continue;
            chosen = pick;
            Log("using " + ext + " files: " + pick.Count);
            foreach (var m in pick) Log("  model " + m + " " + new FileInfo(m).Length + " bytes");
            break;
        }
        Log("separate images " + imageFiles.Count);
        return true;
    }

    static void Unzip(string zip)
    {
        string dir = Path.Combine(Path.GetDirectoryName(zip), Path.GetFileNameWithoutExtension(zip));
        string dirFull = Path.GetFullPath(dir) + "\\";
        using (var fs = File.OpenRead(zip))
        using (var za = new ZipArchive(fs, ZipArchiveMode.Read))
        {
            foreach (var e in za.Entries)
            {
                Log("  zip entry " + e.FullName + " " + e.Length + " bytes");
                if (string.IsNullOrEmpty(e.Name)) continue;
                string dest = Path.GetFullPath(Path.Combine(dir, e.FullName.Replace('/', '\\')));
                if (!dest.StartsWith(dirFull, StringComparison.OrdinalIgnoreCase)) { Log("    outside the folder, skipped"); continue; }
                if (!(File.Exists(dest) && new FileInfo(dest).Length == e.Length))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    using (var s = e.Open())
                    using (var o = File.Create(dest)) s.CopyTo(o);
                }
                Note(dest);
            }
        }
    }

    static bool RunBlender()
    {
        string tsv = Path.Combine(OutDir, "parts.tsv");
        int haveFbx = Directory.Exists(OutDir) ? Directory.GetFiles(OutDir, "*.fbx").Length : 0;
        if (haveFbx >= 10 && File.Exists(tsv))
        {
            Log("blender skipped: " + haveFbx + " FBX and parts.tsv already in " + OutDir);
            goto Parse;
        }
        string blender = File.Exists(BlenderExe) ? BlenderExe : null;
        string bf = @"C:\Program Files\Blender Foundation";
        if (blender == null && Directory.Exists(bf))
            foreach (var d in Directory.GetDirectories(bf).OrderByDescending(x => x))
                if (File.Exists(Path.Combine(d, "blender.exe"))) { blender = Path.Combine(d, "blender.exe"); break; }
        if (blender == null) { Log("blender not found"); return false; }
        Log("blender " + blender);
        Directory.CreateDirectory(OutDir);
        string list = Path.Combine(PartsDir, "parts_list.txt");
        File.WriteAllLines(list, chosen, new UTF8Encoding(false));
        string py = Path.Combine(PartsDir, "parts252.py");
        string code = PyScript.Replace("__LIST__", list.Replace('\\', '/')).Replace("__OUT__", OutDir.Replace('\\', '/')).Replace("__TARGET__", Target.ToString()).Replace("__MINF__", MinFaces.ToString());
        File.WriteAllText(py, code, new UTF8Encoding(false));
        if (File.Exists(tsv)) File.Delete(tsv);
        var psi = new ProcessStartInfo(blender, "-b --factory-startup --python-exit-code 1 --python \"" + py + "\"")
        {
            UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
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
        File.WriteAllText(Path.Combine(PartsDir, "blender_out.txt"), output);
        foreach (var line in output.Split('\n'))
            if (line.Contains("T252") || line.Contains("Error") || line.Contains("Traceback") || line.StartsWith("  File")) Log("  blender: " + line.TrimEnd());
        Log("blender exit " + p.ExitCode + " after " + sw.Elapsed.TotalSeconds.ToString("0") + " s");
        if (p.ExitCode != 0 || !File.Exists(tsv)) { Log("no parts.tsv"); return false; }
    Parse:
        foreach (var line in File.ReadAllLines(tsv, Encoding.UTF8))
        {
            var c = line.Split('\t');
            if (c.Length < 11) continue;
            var part = new Part
            {
                name = c[0], before = long.Parse(c[1]), blenderAfter = long.Parse(c[2]), uvLayers = int.Parse(c[3]), objects = int.Parse(c[4]),
                baseSrc = c[5], normalSrc = c[6]
            };
            var lin = new Color(F(c[7]), F(c[8]), F(c[9]), F(c[10]));
            part.color = lin.gamma;
            parts.Add(part);
        }
        var baseLike = imageFiles.Where(f => IsBase(Path.GetFileNameWithoutExtension(f))).ToList();
        var normalLike = imageFiles.Where(f => Path.GetFileNameWithoutExtension(f).ToLowerInvariant().Contains("normal")).ToList();
        foreach (var part in parts)
        {
            if (part.uvLayers == 0) continue;
            if (string.IsNullOrEmpty(part.baseSrc)) part.baseSrc = Fallback(baseLike, part, "base color");
            if (string.IsNullOrEmpty(part.normalSrc)) part.normalSrc = Fallback(normalLike, part, "normal");
        }
        Log("parts " + parts.Count + ", blender triangles before " + parts.Sum(x => x.before) + " after " + parts.Sum(x => x.blenderAfter));
        return parts.Count > 0;
    }

    static bool IsBase(string n)
    {
        n = n.ToLowerInvariant();
        if (n.Contains("normal")) return false;
        return n.Contains("base") || n.Contains("albedo") || n.Contains("diffuse") || n.Contains("color");
    }

    static string Fallback(List<string> pool, Part part, string kind)
    {
        var m = pool.Where(f => f.ToLowerInvariant().Contains(part.name.ToLowerInvariant())).ToList();
        if (m.Count == 0 && pool.Count == 1) m = pool;
        if (m.Count == 0) return null;
        Log("part " + part.name + " " + kind + " from a separate file " + m[0]);
        return m[0];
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

    static Vector3 rawMin = Vector3.one * float.MaxValue, rawMax = Vector3.one * float.MinValue;
    static Vector3 bakedMin = Vector3.one * float.MaxValue, bakedMax = Vector3.one * float.MinValue;

    static void Grow(ref Vector3 min, ref Vector3 max, Bounds b)
    {
        min = Vector3.Min(min, b.min);
        max = Vector3.Max(max, b.max);
    }

    static void Bake(Mesh mesh)
    {
        var r = Matrix4x4.Rotate(Quaternion.Euler(ANGLE, 0f, 0f));
        var m = r * Matrix4x4.Scale(Vector3.one * BakeScale);
        var vs = mesh.vertices;
        for (int i = 0; i < vs.Length; i++) vs[i] = m.MultiplyPoint3x4(vs[i]);
        mesh.vertices = vs;
        var ns = mesh.normals;
        if (ns != null && ns.Length == vs.Length)
        {
            for (int i = 0; i < ns.Length; i++) ns[i] = r.MultiplyVector(ns[i]).normalized;
            mesh.normals = ns;
        }
        var ts = mesh.tangents;
        if (ts != null && ts.Length == vs.Length)
        {
            for (int i = 0; i < ts.Length; i++)
            {
                var t = ts[i];
                var v = r.MultiplyVector(new Vector3(t.x, t.y, t.z)).normalized;
                ts[i] = new Vector4(v.x, v.y, v.z, t.w);
            }
            mesh.tangents = ts;
        }
    }

    static bool MakeMeshes()
    {
        EnsureFolder(TempDir);
        EnsureFolder(PartAssetDir);
        long total = 0;
        foreach (var part in parts)
        {
            string fbx = Path.Combine(OutDir, part.name + ".fbx");
            if (!File.Exists(fbx)) { Log("missing " + fbx); return false; }
            string asset = TempDir + "/" + part.name + ".fbx";
            File.Copy(fbx, Full(asset), true);
            AssetDatabase.ImportAsset(asset, ImportAssetOptions.ForceSynchronousImport);
            var mi = (ModelImporter)AssetImporter.GetAtPath(asset);
            mi.isReadable = true;
            mi.indexFormat = ModelImporterIndexFormat.UInt32;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.importBlendShapes = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.SaveAndReimport();
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(asset);
            if (go == null) { Log("no model object in " + asset); return false; }
            var root = go.transform;
            var meshes = new List<KeyValuePair<Mesh, Matrix4x4>>();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null) meshes.Add(new KeyValuePair<Mesh, Matrix4x4>(mf.sharedMesh, root.worldToLocalMatrix * mf.transform.localToWorldMatrix));
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr.sharedMesh != null) meshes.Add(new KeyValuePair<Mesh, Matrix4x4>(smr.sharedMesh, root.worldToLocalMatrix * smr.transform.localToWorldMatrix));
            if (meshes.Count == 0) { Log("no mesh in " + asset); return false; }
            Vector3 pivot = Vector3.zero;
            var inst = new List<CombineInstance>();
            foreach (var kv in meshes)
                for (int s = 0; s < kv.Key.subMeshCount; s++)
                    inst.Add(new CombineInstance { mesh = kv.Key, subMeshIndex = s, transform = kv.Value });
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32, name = "HairyCat_" + part.name + "_Mesh" };
            mesh.CombineMeshes(inst.ToArray(), true, true);
            if (mesh.normals == null || mesh.normals.Length == 0) mesh.RecalculateNormals();
            part.hasUv = mesh.uv != null && mesh.uv.Length > 0;
            if (part.hasUv) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            Grow(ref rawMin, ref rawMax, mesh.bounds);
            Bake(mesh);
            mesh.RecalculateBounds();
            Grow(ref bakedMin, ref bakedMax, mesh.bounds);
            string path = PartAssetDir + "/HairyCat_" + part.name + "_Mesh.asset";
            AssetDatabase.CreateAsset(mesh, path);
            part.mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            part.pivot = pivot;
            part.after = TriCount(part.mesh);
            total += part.after;
            Log("part " + part.name + " objects " + part.objects + " triangles before " + part.before + ", blender " + part.blenderAfter + ", unity " + part.after + ", vertices " + part.mesh.vertexCount + ", uv layers " + part.uvLayers + ", uv in unity " + part.hasUv + ", pivot " + pivot.ToString("F4") + ", size " + part.mesh.bounds.size.ToString("F4"));
        }
        AssetDatabase.SaveAssets();
        Log("bake angle X " + ANGLE.ToString("F1") + ", scale " + BakeScale.ToString("F1"));
        Log("whole before bake min " + rawMin.ToString("F4") + " max " + rawMax.ToString("F4") + " size " + (rawMax - rawMin).ToString("F4"));
        var bs = bakedMax - bakedMin;
        Log("whole after bake min " + bakedMin.ToString("F4") + " max " + bakedMax.ToString("F4") + " size " + bs.ToString("F4") + (bs.y > bs.z ? ", y over z as wanted" : ", WARNING y not over z"));
        Log("triangles total after " + total);
        if (total >= Hard) { Log("over " + Hard + ", stopping"); return false; }
        if (total > Limit) Log("over " + Limit + " but under " + Hard);
        return true;
    }

    static bool MakeTextures()
    {
        var done = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        EnsureFolder(TempTexDir);
        foreach (var part in parts)
        {
            part.baseAsset = Tex(part.baseSrc, part.name, "BaseColor", false, done);
            part.normalAsset = Tex(part.normalSrc, part.name, "Normal", true, done);
            Log("part " + part.name + " base " + (part.baseAsset ?? "none") + ", normal " + (part.normalAsset ?? "none"));
        }
        return true;
    }

    static string Tex(string src, string part, string kind, bool normal, Dictionary<string, string> done)
    {
        if (string.IsNullOrEmpty(src)) return null;
        if (!File.Exists(src)) { Log("  texture file missing " + src); return null; }
        string key = Path.GetFullPath(src) + "|" + kind;
        string had;
        if (done.TryGetValue(key, out had)) { Log("  " + kind + " " + src + " shared, already " + had); return had; }
        string ext = Path.GetExtension(src).ToLowerInvariant();
        string tmp = TempTexDir + "/" + done.Count + "_" + kind + ext;
        File.Copy(src, Full(tmp), true);
        AssetDatabase.ImportAsset(tmp, ImportAssetOptions.ForceSynchronousImport);
        string dst = PartAssetDir + "/HairyCat_" + part + "_" + kind + ".png";
        string r = Resize(tmp, dst, normal, normal, src);
        if (r != null) done[key] = r;
        return r;
    }

    static string Resize(string src, string dst, bool linear, bool normal, string orig)
    {
        var ti = AssetImporter.GetAtPath(src) as TextureImporter;
        if (ti == null) { Log("  not a texture: " + src); return null; }
        ti.textureType = TextureImporterType.Default;
        ti.sRGBTexture = !linear;
        ti.maxTextureSize = 16384;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.isReadable = true;
        ti.SaveAndReimport();
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(src);
        if (tex == null) { Log("  could not load " + src); return null; }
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
        Log("  texture " + orig + " " + w + "x" + h + " (" + new FileInfo(Full(src)).Length + " bytes) -> " + dst + " " + nw + "x" + nh + " (" + new FileInfo(Full(dst)).Length + " bytes)");
        return dst;
    }

    static bool MakeMaterials()
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) { Log("URP Lit shader not found; stopping"); return false; }
        foreach (var part in parts)
        {
            var mat = new Material(sh) { name = "HairyCat_" + part.name };
            bool textured = part.baseAsset != null && part.hasUv;
            if (textured)
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(part.baseAsset);
                mat.SetColor("_BaseColor", Color.white);
                mat.SetTexture("_BaseMap", t);
                mat.mainTexture = t;
                if (part.normalAsset != null) { mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(part.normalAsset)); mat.EnableKeyword("_NORMALMAP"); }
            }
            else
            {
                var c = part.color;
                c.a = 1f;
                mat.SetColor("_BaseColor", c);
                Log("part " + part.name + " plain color " + c.ToString("F3") + " because " + (part.baseAsset == null ? "no base color texture" : "no uv"));
            }
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.15f);
            string path = PartAssetDir + "/HairyCat_" + part.name + ".mat";
            AssetDatabase.CreateAsset(mat, path);
            part.mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Log("material " + path + (textured ? " textured" : " plain"));
        }
        AssetDatabase.SaveAssets();
        return true;
    }

    static bool MakePrefab()
    {
        var bmin = Vector3.one * float.MaxValue;
        var bmax = Vector3.one * float.MinValue;
        foreach (var part in parts)
            foreach (var v in part.mesh.vertices)
            {
                var w = v + part.pivot;
                bmin = Vector3.Min(bmin, w);
                bmax = Vector3.Max(bmax, w);
            }
        var shift = new Vector3(-(bmin.x + bmax.x) * 0.5f, -bmin.y, -(bmin.z + bmax.z) * 0.5f);
        catBounds = new Bounds();
        catBounds.SetMinMax(bmin + shift, bmax + shift);
        var go = new GameObject("HairyCat");
        try
        {
            go.transform.position = Vector3.zero;
            foreach (var part in parts)
            {
                var c = new GameObject(part.name);
                c.transform.SetParent(go.transform, false);
                c.transform.localPosition = part.pivot + shift;
                c.transform.localRotation = Quaternion.identity;
                c.transform.localScale = Vector3.one;
                c.AddComponent<MeshFilter>().sharedMesh = part.mesh;
                c.AddComponent<MeshRenderer>().sharedMaterial = part.mat;
            }
            prefab = PrefabUtility.SaveAsPrefabAsset(go, ModelDir + "/HairyCat.prefab");
        }
        finally { Object.DestroyImmediate(go); }
        Log("prefab " + (prefab != null ? ModelDir + "/HairyCat.prefab" : "not saved") + ", children " + parts.Count + ", shift " + shift.ToString("F4") + ", bounds min " + catBounds.min.ToString("F4") + " max " + catBounds.max.ToString("F4") + " size " + catBounds.size.ToString("F4"));
        return prefab != null;
    }

    static bool MakeScene()
    {
        EnsureFolder("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.5f);
        var b = catBounds;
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
        RenderTo(sceneCamera, Path.Combine(PartsDir, "HairyCatParts_render.png"));
        var t = sceneCamera.transform;
        var center = catBounds.center;
        var pos = t.position;
        t.position = new Vector3(pos.x, pos.y, 2f * center.z - pos.z);
        t.LookAt(center);
        RenderTo(sceneCamera, Path.Combine(PartsDir, "HairyCatParts_render_back.png"));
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
            if (!folder.StartsWith("Assets/Temp252")) rels.Add(Full(folder + ".meta").Substring(Root().Length + 1));
        rels.Add(Full(ScenePath).Substring(Root().Length + 1));
        rels.Add(Full(ScenePath + ".meta").Substring(Root().Length + 1));
        foreach (var rel in rels.Distinct(StringComparer.OrdinalIgnoreCase))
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
            foreach (var a in new[] { ScenePath, ModelDir, TempDir })
                if (AssetDatabase.IsValidFolder(a) || File.Exists(Full(a))) Log("delete " + a + ": " + AssetDatabase.DeleteAsset(a));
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
