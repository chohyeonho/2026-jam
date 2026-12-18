// 임시 가지 tdlgcmp 의 대조 시험. 합치지 않는다.
// 정본(사람이 다시 쓴 대사 1차 완성본)과 VNMain.yarn 에서 '화자: 대사' 줄만 뽑아 견주고, 다른 줄을 파일에 적는다.
// call: unity-test <worktree> EditMode DialogueCompare311 TestName
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

public class DialogueCompare311
{
    const string Canon = @"C:\Users\robor\Documents\GitHub\DJ\tmp\attachments\081017_회오리털복복_대사_0720_깨끗한판.md 1차 완성.md";
    const string Report = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\대사_대조_311.txt";
    static readonly Regex Spoken = new Regex(@"^([^\s:]+):(.*)$");

    static string StripLeadingParen(string s)
    {
        if (!s.StartsWith("(")) return s;
        int depth = 0;
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == '(') depth++;
            else if (s[i] == ')') { depth--; if (depth == 0) return s.Substring(i + 1).Trim(); }
        }
        return "";
    }

    static List<string> FromCanon(List<string> skipped)
    {
        var list = new List<string>();
        foreach (string raw in File.ReadAllLines(Canon, Encoding.UTF8))
        {
            string s = raw.Trim();
            if (s.Length == 0 || s.StartsWith("#")) continue;
            s = StripLeadingParen(s);
            if (s.Length == 0) continue;
            Match m = Spoken.Match(s);
            if (!m.Success || m.Groups[2].Value.Trim().Length == 0) { skipped.Add("정본 " + s); continue; }
            list.Add(m.Groups[1].Value + ":" + m.Groups[2].Value.TrimEnd());
        }
        return list;
    }

    static List<string> FromYarn(List<string> skipped)
    {
        var list = new List<string>();
        string path = Path.Combine(Application.dataPath, "Dialogue/VNMain.yarn");
        foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
        {
            string s = raw.Trim();
            if (s.Length == 0 || s.StartsWith("<<") || s.StartsWith("//") || s.StartsWith("title:") || s == "---" || s == "===") continue;
            if (s.StartsWith("->")) s = s.Substring(2).Trim();
            s = Regex.Replace(s, @"\s*#line:\S+\s*$", "");
            Match m = Spoken.Match(s);
            if (!m.Success) { skipped.Add("대본 " + s); continue; }
            list.Add(m.Groups[1].Value + ":" + m.Groups[2].Value.TrimEnd());
        }
        return list;
    }

    [Test]
    public void CompareSpokenLines()
    {
        var skipped = new List<string>();
        List<string> canon = FromCanon(skipped);
        List<string> yarn = FromYarn(skipped);
        var left = new List<string>(yarn);
        var onlyCanon = new List<string>();
        foreach (string c in canon) { if (!left.Remove(c)) onlyCanon.Add(c); }
        var sb = new StringBuilder();
        sb.AppendLine("정본 대사 줄 " + canon.Count + ", 대본 대사 줄 " + yarn.Count);
        sb.AppendLine("다른 줄: 정본에만 " + onlyCanon.Count + ", 대본에만 " + left.Count + ", 합 " + (onlyCanon.Count + left.Count));
        sb.AppendLine("");
        sb.AppendLine("[정본에만 있는 줄]");
        foreach (string s in onlyCanon) sb.AppendLine(s);
        sb.AppendLine("[대본에만 있는 줄]");
        foreach (string s in left) sb.AppendLine(s);
        sb.AppendLine("[화자가 없어 견주지 않은 줄]");
        foreach (string s in skipped) sb.AppendLine(s);
        File.WriteAllText(Report, sb.ToString(), new UTF8Encoding(false));
        Assert.AreEqual(0, onlyCanon.Count + left.Count, sb.ToString());
    }
}
