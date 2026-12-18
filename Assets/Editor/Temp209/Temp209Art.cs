// temp: order 209. Makes the Chickxel-format sample sheet, its .meta, four .anim and JamHero.controller
// in the check worktree and copies them back to Mine. Removed before the branch ends.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

[InitializeOnLoad]
static class Temp209Art
{
    // 1: build everything. 2: re-export the sheet with walk_1's beak recoloured and compare ids.
    const int Phase = 2;
    // a new tag runs the same phase once more
    const string Tag = "b";
    const string Mine = @"C:\Users\robor\orca\workspaces\before-2026-jam\consumer-worker-183433-8";
    const string Report = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\209_art.txt";
    const string Dir = "Assets/Art/Samples/ChickxelHero";
    const string Png = Dir + "/JamHero.png";
    const int W = 32, Gap = 1, N = 12, SheetW = N * W + (N - 1) * Gap;

    static readonly string[] Names =
    {
        "JamHero_idle_0", "JamHero_idle_1",
        "JamHero_walk_0", "JamHero_walk_1", "JamHero_walk_2", "JamHero_walk_3",
        "JamHero_jump_0", "JamHero_jump_1",
        "JamHero_attack_0", "JamHero_attack_1", "JamHero_attack_2", "JamHero_attack_3",
    };

    static readonly string[] Anims = { "idle", "walk", "jump", "attack" };

    static readonly Color32 Clear = new Color32(0, 0, 0, 0);
    static readonly Color32 Line = new Color32(58, 36, 24, 255);
    static readonly Color32 Yellow = new Color32(255, 214, 64, 255);
    static readonly Color32 Shade = new Color32(232, 160, 40, 255);
    static readonly Color32 Orange = new Color32(240, 112, 32, 255);
    static readonly Color32 White = new Color32(255, 250, 240, 255);
    static readonly Color32 Red = new Color32(220, 40, 48, 255);

    struct Pose
    {
        public int Dx, Dy, FarX, FarLift, NearX, NearLift, Wx, Wy, Wrx, Wry;
        public bool Impact;
        public Pose(int dx, int dy, int farX, int farLift, int nearX, int nearLift, int wx, int wy, int wrx, int wry, bool impact = false)
        {
            Dx = dx; Dy = dy; FarX = farX; FarLift = farLift; NearX = nearX; NearLift = nearLift;
            Wx = wx; Wy = wy; Wrx = wrx; Wry = wry; Impact = impact;
        }
    }

    static readonly Pose[] Poses =
    {
        new Pose(0, 0, 12, 0, 16, 0, 13, 12, 3, 2),   // idle_0 base
        new Pose(0, -1, 12, 0, 16, 0, 13, 12, 3, 2),  // idle_1 body 1px lower
        new Pose(0, 0, 17, 0, 10, 1, 13, 12, 3, 2),   // walk_0 left (far) foot contact
        new Pose(0, 1, 14, 0, 12, 2, 13, 12, 3, 2),   // walk_1 passing
        new Pose(0, 0, 10, 1, 17, 0, 13, 12, 3, 2),   // walk_2 right (near) foot contact
        new Pose(0, 1, 12, 2, 14, 0, 13, 12, 3, 2),   // walk_3 passing
        new Pose(0, -1, 12, 0, 16, 0, 12, 14, 3, 2),  // jump_0 take-off crouch
        new Pose(0, 2, 12, 0, 16, 2, 11, 17, 3, 2),   // jump_1 air
        new Pose(-1, 0, 11, 0, 16, 0, 10, 16, 3, 2),  // attack_0 wind-up
        new Pose(0, 0, 12, 0, 16, 0, 17, 18, 3, 2),   // attack_1 swing
        new Pose(1, 0, 12, 0, 18, 0, 24, 12, 4, 2, true), // attack_2 hit
        new Pose(0, 0, 12, 0, 16, 0, 16, 11, 3, 2),   // attack_3 recover
    };

    static Temp209Art() { EditorApplication.delayCall += Run; }

    static string Root => Directory.GetParent(Application.dataPath).FullName;
    static string Marker => Path.Combine(Root, "Library", "Temp209Art_phase" + Phase + Tag + ".done");
    static string Prior = "";

    static void Run()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += Run; return; }
        if (File.Exists(Marker)) return;
        File.WriteAllText(Marker, DateTime.Now.ToString("o"));
        Prior = Phase == 2 && File.Exists(Report) ? File.ReadAllText(Report) : "";
        var log = new StringBuilder();
        log.AppendLine("== Temp209Art phase " + Phase + Tag + " " + DateTime.Now.ToString("o") + " root " + Root);
        Flush(log, "start");
        try { if (Phase == 1) Build(log); else Reexport(log); }
        catch (Exception e) { log.AppendLine("ERROR " + e); }
        Flush(log, "end");
    }

    // Writes the whole log so far after every step, to the order's report and to a copy under Mine/Temp,
    // so a run cut off midway still says how far it got.
    static void Flush(StringBuilder log, string step)
    {
        log.AppendLine("-- step " + step + " " + DateTime.Now.ToString("HH:mm:ss.fff"));
        try { Directory.CreateDirectory(Path.GetDirectoryName(Report)); File.WriteAllText(Report, Prior + log); }
        catch (Exception e) { log.AppendLine("report write failed: " + e.Message); }
        try { var p = Path.Combine(Mine, "Temp", "Temp209_art_log.txt"); Directory.CreateDirectory(Path.GetDirectoryName(p)); File.WriteAllText(p, Prior + log); }
        catch (Exception e) { log.AppendLine("fallback write failed: " + e.Message); }
    }

    static bool Ell(int x, int y, int cx, int cy, int rx, int ry)
    {
        float a = (x - cx) / (rx + 0.5f), b = (y - cy) / (ry + 0.5f);
        return a * a + b * b <= 1f;
    }

    static Color32[,] DrawFrame(Pose p, Color32 beak)
    {
        var g = new Color32[W, W];
        var body = new bool[W, W];
        for (int x = 0; x < W; x++)
            for (int y = 0; y < W; y++)
            {
                body[x, y] = Ell(x, y, 15 + p.Dx, 12 + p.Dy, 7, 6) || Ell(x, y, 18 + p.Dx, 20 + p.Dy, 5, 5);
                g[x, y] = Clear;
            }
        for (int x = 0; x < W; x++)
            for (int y = 0; y < W; y++)
            {
                if (body[x, y]) { g[x, y] = y <= 8 + p.Dy ? Shade : Yellow; continue; }
                bool edge = (x > 0 && body[x - 1, y]) || (x < W - 1 && body[x + 1, y]) || (y > 0 && body[x, y - 1]) || (y < W - 1 && body[x, y + 1]);
                if (edge) g[x, y] = Line;
            }
        int wy = p.Wy + p.Dy;
        for (int x = 0; x < W; x++)
            for (int y = 0; y < W; y++)
                if (Ell(x, y, p.Wx, wy, p.Wrx + 1, p.Wry + 1)) g[x, y] = Ell(x, y, p.Wx, wy, p.Wrx, p.Wry) ? Shade : Line;
        Set(g, 20 + p.Dx, 21 + p.Dy, Line);
        Set(g, 20 + p.Dx, 22 + p.Dy, Line);
        Set(g, 21 + p.Dx, 22 + p.Dy, White);
        for (int i = 0; i < 3; i++) Set(g, 24 + p.Dx + i, 20 + p.Dy, beak);
        for (int i = 0; i < 2; i++) Set(g, 24 + p.Dx + i, 19 + p.Dy, beak);
        Foot(g, body, p.FarX, p.FarLift, p.Dy, Shade);
        Foot(g, body, p.NearX, p.NearLift, p.Dy, Orange);
        if (p.Impact)
        {
            Set(g, 30, 12, White); Set(g, 31, 12, White); Set(g, 30, 14, White);
            Set(g, 30, 10, White); Set(g, 29, 15, White); Set(g, 29, 9, White);
        }
        return g;
    }

    static void Foot(Color32[,] g, bool[,] body, int fx, int lift, int dy, Color32 c)
    {
        int fy = 4 + lift;
        for (int i = 0; i < 3; i++) Set(g, fx + i, fy, c);
        for (int y = fy + 1; y <= 5 + dy; y++) if (!body[fx, y]) Set(g, fx, y, c);
    }

    static void Set(Color32[,] g, int x, int y, Color32 c)
    {
        if (x >= 0 && x < W && y >= 0 && y < W) g[x, y] = c;
    }

    static byte[] EncodeSheet(int redBeakFrame, StringBuilder log)
    {
        var px = new Color32[SheetW * W];
        for (int i = 0; i < px.Length; i++) px[i] = Clear;
        var soles = new List<string>();
        var colours = new HashSet<int>();
        for (int f = 0; f < N; f++)
        {
            var g = DrawFrame(Poses[f], f == redBeakFrame ? Red : Orange);
            int ox = f * (W + Gap), low = -1;
            for (int y = W - 1; y >= 0; y--)
                for (int x = 0; x < W; x++)
                {
                    var c = g[x, y];
                    px[y * SheetW + ox + x] = c;
                    if (c.a != 0) { low = y; colours.Add((c.r << 24) | (c.g << 16) | (c.b << 8) | c.a); }
                }
            soles.Add(Names[f] + "=" + low);
        }
        log.AppendLine("sheet " + SheetW + "x" + W + ", colours " + colours.Count + ", lowest opaque row per frame: " + string.Join(" ", soles));
        var tex = new Texture2D(SheetW, W, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        var bytes = tex.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(tex);
        return bytes;
    }

    static void Build(StringBuilder log)
    {
        if (AssetDatabase.IsValidFolder(Dir)) log.AppendLine("deleted earlier " + Dir + ": " + AssetDatabase.DeleteAsset(Dir));
        Directory.CreateDirectory(Path.Combine(Root, Dir));
        File.WriteAllBytes(Path.Combine(Root, Png), EncodeSheet(-1, log));
        Flush(log, "png written");
        /* no whole-project Refresh: it could read the next queued checkout and reload mid-run */
        AssetDatabase.ImportAsset(Png, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        Flush(log, "png imported");

        var ti = (TextureImporter)AssetImporter.GetAtPath(Png);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = 32;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.alphaIsTransparency = true;
        ti.isReadable = false;
        var st = new TextureImporterSettings();
        ti.ReadTextureSettings(st);
        st.spriteMeshType = SpriteMeshType.FullRect;
        st.spriteAlignment = (int)SpriteAlignment.Custom;
        st.spritePivot = new Vector2(0.5f, 0.125f);
        st.spriteGenerateFallbackPhysicsShape = false;
        ti.SetTextureSettings(st);
        var metas = new SpriteMetaData[N];
        for (int i = 0; i < N; i++)
            metas[i] = new SpriteMetaData
            {
                name = Names[i],
                rect = new Rect(i * (W + Gap), 0, W, W),
                alignment = (int)SpriteAlignment.Custom,
                pivot = new Vector2(0.5f, 0.125f),
                border = Vector4.zero,
            };
#pragma warning disable 0618
        ti.spritesheet = metas;
#pragma warning restore 0618
        ti.SaveAndReimport();
        Flush(log, "importer set");

        var sp = AssetDatabase.LoadAllAssetRepresentationsAtPath(Png).OfType<Sprite>().ToDictionary(s => s.name);
        log.AppendLine("sprites " + sp.Count + ": " + string.Join(", ", sp.Values.OrderBy(s => s.rect.x).Select(s => s.name + " rect " + s.rect + " pivot " + s.pivot + " ppu " + s.pixelsPerUnit)));
        Flush(log, "sprites");

        var idle = Clip("idle", sp, "JamHero_idle_", new[] { 0, 1 }, new[] { 0f, 0.25f }, 0.5f, true);
        var walk = Clip("walk", sp, "JamHero_walk_", new[] { 0, 1, 2, 3 }, new[] { 0f, 0.125f, 0.25f, 0.375f }, 0.5f, true);
        var jump = Clip("jump", sp, "JamHero_jump_", new[] { 0, 1 }, new[] { 0f, 0.1f }, 0.25f, false);
        var attack = Clip("attack", sp, "JamHero_attack_", new[] { 0, 1, 2, 3 }, new[] { 0f, 0.1f, 0.2f, 0.3f }, 0.4f, false);
        Flush(log, "clips");

        var c = AnimatorController.CreateAnimatorControllerAtPath(Dir + "/JamHero.controller");
        c.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
        c.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        c.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        var sm = c.layers[0].stateMachine;
        var sIdle = sm.AddState("Idle", new Vector3(300, 0, 0)); sIdle.motion = idle;
        var sWalk = sm.AddState("Walk", new Vector3(300, 120, 0)); sWalk.motion = walk;
        var sJump = sm.AddState("Jump", new Vector3(560, 60, 0)); sJump.motion = jump;
        var sAttack = sm.AddState("Attack", new Vector3(40, 60, 0)); sAttack.motion = attack;
        sm.defaultState = sIdle;
        var If = AnimatorConditionMode.If;
        var IfNot = AnimatorConditionMode.IfNot;
        foreach (var s in new[] { sIdle, sWalk, sAttack }) Tr(s, sJump, false, (IfNot, "Grounded"));
        foreach (var s in new[] { sIdle, sWalk }) Tr(s, sAttack, false, (If, "Attack"), (If, "Grounded"));
        Tr(sIdle, sWalk, false, (If, "Grounded"), (If, "IsMoving"));
        Tr(sWalk, sIdle, false, (If, "Grounded"), (IfNot, "IsMoving"));
        Tr(sJump, sIdle, false, (If, "Grounded"), (IfNot, "IsMoving"));
        Tr(sJump, sWalk, false, (If, "Grounded"), (If, "IsMoving"));
        Tr(sAttack, sIdle, true, (IfNot, "IsMoving"));
        Tr(sAttack, sWalk, true, (If, "IsMoving"));
        EditorUtility.SetDirty(c);
        AssetDatabase.SaveAssets();
        /* no whole-project Refresh: it could read the next queued checkout and reload mid-run */
        Flush(log, "controller");

        var paths = new List<string> { Png };
        paths.AddRange(Anims.Select(a => Dir + "/" + a + ".anim"));
        paths.Add(Dir + "/JamHero.controller");
        foreach (var p in paths) log.AppendLine("asset " + p + " guid " + AssetDatabase.AssetPathToGUID(p));
        foreach (var s in sp.Values.OrderBy(s => s.rect.x))
        {
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(s, out string guid, out long id);
            log.AppendLine("sprite " + s.name + " guid " + guid + " fileID " + id);
        }
        LogAnimRefs(log);
        foreach (var cs in sm.states)
            foreach (var t in cs.state.transitions)
                log.AppendLine("transition " + cs.state.name + "->" + t.destinationState.name + " exit " + t.hasExitTime + "/" + t.exitTime + " dur " + t.duration + " when " + string.Join(" & ", t.conditions.Select(k => k.mode + " " + k.parameter)));
        Flush(log, "listed");

        var copy = new List<string> { "Assets/Art.meta", "Assets/Art/Samples.meta", Dir + ".meta" };
        foreach (var p in paths) { copy.Add(p); copy.Add(p + ".meta"); }
        foreach (var p in copy) CopyBack(p, log);
        Verify(log, copy);
    }

    static AnimationClip Clip(string name, Dictionary<string, Sprite> sp, string prefix, int[] frames, float[] times, float end, bool loop)
    {
        var clip = new AnimationClip { frameRate = 40, name = name };
        var keys = new List<ObjectReferenceKeyframe>();
        for (int i = 0; i < frames.Length; i++) keys.Add(new ObjectReferenceKeyframe { time = times[i], value = sp[prefix + frames[i]] });
        keys.Add(new ObjectReferenceKeyframe { time = end, value = sp[prefix + frames[frames.Length - 1]] });
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());
        var s = AnimationUtility.GetAnimationClipSettings(clip);
        s.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, s);
        AssetDatabase.CreateAsset(clip, Dir + "/" + name + ".anim");
        return clip;
    }

    static void Tr(AnimatorState from, AnimatorState to, bool exit, params (AnimatorConditionMode mode, string param)[] conds)
    {
        var t = from.AddTransition(to);
        t.hasExitTime = exit;
        if (exit) t.exitTime = 1f;
        t.hasFixedDuration = true;
        t.duration = 0f;
        t.offset = 0f;
        foreach (var k in conds) t.AddCondition(k.mode, 0f, k.param);
    }

    static void LogAnimRefs(StringBuilder log)
    {
        foreach (var a in Anims)
        {
            var text = File.ReadAllText(Path.Combine(Root, Dir, a + ".anim"));
            var refs = Regex.Matches(text, @"\{fileID: (-?\d+), guid: (\w+), type: 3\}").Cast<Match>().Select(m => m.Groups[1].Value + "/" + m.Groups[2].Value);
            log.AppendLine("anim " + a + " refs " + string.Join(" ", refs));
        }
    }

    static void CopyBack(string rel, StringBuilder log)
    {
        var src = Path.Combine(Root, rel);
        var dst = Path.Combine(Mine, rel);
        if (!File.Exists(src)) { log.AppendLine("missing " + rel); return; }
        if (string.Equals(Path.GetFullPath(src), Path.GetFullPath(dst), StringComparison.OrdinalIgnoreCase)) { log.AppendLine("same place " + rel); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(dst));
        File.Copy(src, dst, true);
        log.AppendLine("copied " + rel + " (" + new FileInfo(src).Length + " bytes)");
    }

    static void Verify(StringBuilder log, List<string> rels)
    {
        string pngGuid = AssetDatabase.AssetPathToGUID(Png);
        var meta = File.ReadAllText(Path.Combine(Root, Png + ".meta"));
        var mGuid = Regex.Match(meta, @"^guid: (\w+)", RegexOptions.Multiline).Groups[1].Value;
        var entries = Regex.Matches(meta, @"^\s+name: (JamHero_\w+)", RegexOptions.Multiline).Cast<Match>().Select(m => m.Groups[1].Value).ToList();
        log.AppendLine("verify png meta guid " + mGuid + " db guid " + pngGuid + " match " + (mGuid == pngGuid) + "; sprite name lines " + entries.Count + " distinct " + entries.Distinct().Count() + " all names present " + Names.All(entries.Contains));
        foreach (var a in Anims)
        {
            var text = File.ReadAllText(Path.Combine(Root, Dir, a + ".anim"));
            var g = Regex.Matches(text, @"guid: (\w+), type: 3").Cast<Match>().Select(m => m.Groups[1].Value).ToList();
            log.AppendLine("verify anim " + a + " keys " + g.Count + " all point at png guid " + (g.Count > 0 && g.All(x => x == pngGuid)) + " " + Regex.Match(text, @"m_LoopTime: \d").Value);
        }
        foreach (var r in rels)
        {
            var s = Path.Combine(Root, r); var d = Path.Combine(Mine, r);
            if (!File.Exists(s) || !File.Exists(d)) { log.AppendLine("verify copy " + r + " missing"); continue; }
            log.AppendLine("verify copy " + r + " bytes " + new FileInfo(s).Length + " same " + File.ReadAllBytes(s).SequenceEqual(File.ReadAllBytes(d)));
        }
    }

    static Dictionary<string, string> SpriteIds()
    {
        var d = new Dictionary<string, string>();
        foreach (var s in AssetDatabase.LoadAllAssetRepresentationsAtPath(Png).OfType<Sprite>())
        {
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(s, out string guid, out long id);
            d[s.name] = guid + "/" + id + " rect " + s.rect + " pivot " + s.pivot;
        }
        return d;
    }

    static void Reexport(StringBuilder log)
    {
        var metaPath = Path.Combine(Root, Png + ".meta");
        string metaBefore = File.ReadAllText(metaPath);
        var animBefore = Anims.ToDictionary(a => a, a => File.ReadAllText(Path.Combine(Root, Dir, a + ".anim")));
        string guidBefore = AssetDatabase.AssetPathToGUID(Png);
        var idsBefore = SpriteIds();
        var oldBytes = File.ReadAllBytes(Path.Combine(Root, Png));

        var newBytes = EncodeSheet(3, log);
        File.WriteAllBytes(Path.Combine(Root, Png), newBytes);
        AssetDatabase.ImportAsset(Png, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        /* no whole-project Refresh: it could read the next queued checkout and reload mid-run */
        Flush(log, "reimported");

        var oldTex = new Texture2D(2, 2); ImageConversion.LoadImage(oldTex, oldBytes);
        var newTex = new Texture2D(2, 2); ImageConversion.LoadImage(newTex, newBytes);
        var a1 = oldTex.GetPixels32(); var b1 = newTex.GetPixels32();
        var changed = new List<string>();
        for (int i = 0; i < Math.Min(a1.Length, b1.Length); i++)
            if (a1[i].r != b1[i].r || a1[i].g != b1[i].g || a1[i].b != b1[i].b || a1[i].a != b1[i].a) changed.Add((i % oldTex.width) + "," + (i / oldTex.width));
        log.AppendLine("png pixels changed " + changed.Count + " at " + string.Join(" ", changed) + " (walk_1 is x " + 3 * (W + Gap) + ".." + (3 * (W + Gap) + W - 1) + ")");

        string metaAfter = File.ReadAllText(metaPath);
        string guidAfter = AssetDatabase.AssetPathToGUID(Png);
        log.AppendLine("png guid before " + guidBefore + " after " + guidAfter + " same " + (guidBefore == guidAfter));
        log.AppendLine("png .meta text same " + (metaBefore == metaAfter));
        if (metaBefore != metaAfter)
        {
            var la = metaBefore.Split('\n'); var lb = metaAfter.Split('\n');
            for (int i = 0; i < Math.Max(la.Length, lb.Length); i++)
            {
                string x = i < la.Length ? la[i] : "", y = i < lb.Length ? lb[i] : "";
                if (x != y) log.AppendLine("  meta line " + (i + 1) + ": '" + x.TrimEnd() + "' -> '" + y.TrimEnd() + "'");
            }
        }
        var idsAfter = SpriteIds();
        foreach (var n in Names)
        {
            idsBefore.TryGetValue(n, out var x); idsAfter.TryGetValue(n, out var y);
            log.AppendLine("sprite " + n + " before " + x + " after " + y + " same " + (x == y && x != null));
        }
        foreach (var a in Anims)
            log.AppendLine("anim " + a + " text same " + (animBefore[a] == File.ReadAllText(Path.Combine(Root, Dir, a + ".anim"))));
        foreach (var a in Anims)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Dir + "/" + a + ".anim");
            var b = AnimationUtility.GetObjectReferenceCurveBindings(clip).First();
            var keys = AnimationUtility.GetObjectReferenceCurve(clip, b);
            log.AppendLine("anim " + a + " resolves " + string.Join(" ", keys.Select(k => k.time + ":" + (k.value != null ? k.value.name : "MISSING"))));
        }
        LogAnimRefs(log);
        CopyBack(Png, log);
    }
}
