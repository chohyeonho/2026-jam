using System.IO;
using System.Text;
using UnityEditor;

// Temporary, only on the work branch t140c: copies Scripts (with .meta) and LICENSE of the
// Animation Sequencer clone (https://github.com/brunomikoski/Animation-Sequencer, 26d5395)
// byte for byte into the worker worktree's Assets/Plugins/BrunoMikoski/AnimationSequencer.
[InitializeOnLoad]
static class Juice140CopyTmp
{
    const string Src = "C:/Users/robor/Documents/GitHub/DJ/tmp/clones/Animation-Sequencer";
    const string Dst = "C:/Users/robor/orca/workspaces/before-2026-jam/consumer-worker-184838-11/Assets/Plugins/BrunoMikoski";
    const string Log = "C:/Users/robor/Documents/GitHub/DJ/tmp/juice_copy_140.txt";

    static Juice140CopyTmp()
    {
        var sb = new StringBuilder();
        sb.AppendLine("copy 140c-1 " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        try
        {
            var seq = Path.Combine(Dst, "AnimationSequencer");
            if (Directory.Exists(seq))
            {
                sb.AppendLine("exists, skipped " + seq);
                File.WriteAllText(Log, sb.ToString());
                return;
            }
            Directory.CreateDirectory(seq);
            int n = 0;
            foreach (var f in Directory.GetFiles(Path.Combine(Src, "Scripts"), "*", SearchOption.AllDirectories))
            {
                var rel = f.Substring(Src.Length + 1);
                var to = Path.Combine(seq, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                File.Copy(f, to);
                n++;
            }
            foreach (var f in Directory.GetFiles(Src))
            {
                var name = Path.GetFileName(f);
                sb.AppendLine("root file " + name);
                if (name == "Scripts.meta" || name.StartsWith("LICENSE"))
                {
                    File.Copy(f, Path.Combine(seq, name));
                    sb.AppendLine("  copied " + name);
                    n++;
                }
            }
            FolderMeta(Dst + ".meta", sb);
            FolderMeta(seq + ".meta", sb);
            sb.AppendLine("files copied " + n);
        }
        catch (System.Exception e)
        {
            sb.AppendLine("error " + e);
        }
        File.WriteAllText(Log, sb.ToString());
    }

    static void FolderMeta(string path, StringBuilder sb)
    {
        if (File.Exists(path)) { sb.AppendLine("meta kept " + path); return; }
        File.WriteAllText(path, "fileFormatVersion: 2\nguid: " + System.Guid.NewGuid().ToString("N") + "\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n");
        sb.AppendLine("meta made " + path);
    }
}
