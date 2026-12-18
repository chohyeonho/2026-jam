// temp: 주문 166 2단계 확인용. 끝에 지운다.
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
static class Temp166Probe
{
    const string Clone = "C:/Users/robor/Documents/GitHub/DJ/tmp/clones/Game-Side-Mobile";
    const string Mine = "C:/Users/robor/orca/workspaces/before-2026-jam/consumer-worker-182655-4";
    const string Report = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/166b_probe.txt";

    static Temp166Probe()
    {
        var sb = new StringBuilder();
        try
        {
            string root = Path.GetDirectoryName(Application.dataPath).Replace('\\', '/');
            sb.AppendLine("root " + root);
            foreach (var dir in new[] { "Assets/Scripts/Player", "Assets/Scripts/Bootstrap" })
            {
                var metas = Directory.GetFiles(root + "/" + dir, "*.meta", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')).ToList();
                metas.Add(root + "/" + dir + ".meta");
                foreach (var src in metas)
                {
                    if (!File.Exists(src)) { sb.AppendLine("missing " + src); continue; }
                    string rel = src.Substring(root.Length + 1);
                    string dst = Mine + "/" + rel;
                    string guid = File.ReadAllLines(src).FirstOrDefault(l => l.StartsWith("guid:"));
                    if (File.Exists(dst)) { sb.AppendLine("exists " + rel + " " + guid); continue; }
                    File.Copy(src, dst);
                    sb.AppendLine("copied " + rel + " " + guid);
                }
            }

            for (int i = 0; i < 32; i++)
            {
                string n = LayerMask.LayerToName(i);
                if (!string.IsNullOrEmpty(n)) sb.AppendLine("layer " + i + " " + n);
            }

            string lv3 = Clone + "/Assets/Scenes/Starter Levels/Levels/Lv3.unity";
            var lines = File.ReadAllLines(lv3);
            int start = 0;
            for (int i = 0; i <= lines.Length; i++)
            {
                if (i == lines.Length || lines[i].StartsWith("--- "))
                {
                    bool hit = false;
                    for (int j = start; j < i; j++) if (lines[j].Contains("d1c4c34b234d1a64d88588a4de35acd9")) hit = true;
                    if (hit)
                    {
                        sb.AppendLine("== Lv3 block " + (start + 1) + "-" + i);
                        for (int j = start; j < i && j < start + 300; j++) sb.AppendLine((j + 1) + ": " + lines[j]);
                    }
                    start = i;
                }
            }

            foreach (var guid in new[] { "2652ca7cc89978940bb14de65430fd00", "40de9a8703e2e5a47882b0b86451c741" })
            {
                foreach (var m in Directory.GetFiles(Clone + "/Assets", "*.meta", SearchOption.AllDirectories))
                {
                    var ml = File.ReadAllLines(m);
                    if (!ml.Any(l => l.Trim() == "guid: " + guid)) continue;
                    string asset = m.Substring(0, m.Length - 5);
                    sb.AppendLine("== " + guid + " " + asset);
                    if (asset.EndsWith(".png"))
                    {
                        var b = File.ReadAllBytes(asset);
                        int w = (b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19];
                        int h = (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23];
                        sb.AppendLine("png " + w + "x" + h);
                        for (int j = 0; j < ml.Length; j++)
                            if (ml[j].Contains("spritePixelsToUnits") || ml[j].Contains("spriteMode") || ml[j].Contains("-1363835404106015672"))
                                for (int k = Math.Max(0, j - 14); k < Math.Min(ml.Length, j + 3); k++) sb.AppendLine((k + 1) + ": " + ml[k]);
                    }
                    else
                    {
                        var al = File.ReadAllLines(asset);
                        for (int j = 0; j < al.Length; j++) sb.AppendLine((j + 1) + ": " + al[j]);
                    }
                }
            }
        }
        catch (Exception e) { sb.AppendLine("error " + e); }
        File.WriteAllText(Report, sb.ToString());
    }
}
