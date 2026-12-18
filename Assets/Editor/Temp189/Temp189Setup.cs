// temp: order 182/189 2단계. 확인용 편집기에서 패키지를 다시 풀고 앨리스 그림 셋을 일꾼 worktree로 옮긴다. 끝에 지운다.
// 그림 복사는 DJ/tmp/order182_temp/CopyAliceArt.cs 꼴이고, 자리만 폴더 규칙 Assets/Art/Stage/Alice/ 로 바꿨다.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;

static class Temp189Setup
{
    const string Log = "C:/Users/robor/Documents/GitHub/DJ/tmp/order189_temp/temp189_log.txt";
    const string Worktree = "C:/Users/robor/orca/workspaces/before-2026-jam/consumer-worker-174023-56/";
    const string SourceFolder = "C:/Users/robor/Documents/GitHub/DJ/.wiki/앨리스/output/artifacts/1213_앨리스 기획 덱/그림/";

    static readonly string[,] Pictures =
    {
        { "1216_앨리스_정본.png", "Alice_normal.png" },
        { "1215_흰토끼_답_그림1.png", "WhiteRabbit_normal.png" },
        { "1222_공터_답_그림1.png", "Bg_clearing.png" },
    };

    static void L(string s) { File.AppendAllText(Log, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + s + "\n"); }

    [InitializeOnLoadMethod]
    static void Run()
    {
        L("시작: dataPath " + Application.dataPath);
        string target = Worktree + "Assets/Art/Stage/Alice";
        Directory.CreateDirectory(target);
        for (int i = 0; i < Pictures.GetLength(0); i++)
        {
            string from = SourceFolder + Pictures[i, 0];
            string to = Path.Combine(target, Pictures[i, 1]);
            if (File.Exists(to)) { L("있음: " + to); continue; }
            if (!File.Exists(from)) { L("원본 없음: " + from); continue; }
            File.Copy(from, to);
            L("옮김: " + from + " -> " + to + " (" + new FileInfo(to).Length + " 바이트)");
        }

        if (!SessionState.GetBool("Temp189Resolved", false))
        {
            SessionState.SetBool("Temp189Resolved", true);
            L("Client.Resolve 부름");
            Client.Resolve();
        }
        else
        {
            L("Resolve는 이 세션에서 이미 불렀다");
        }

        list = Client.List(false, false);
        EditorApplication.update += Poll;
    }

    static UnityEditor.PackageManager.Requests.ListRequest list;

    static void Poll()
    {
        if (list == null || !list.IsCompleted) return;
        EditorApplication.update -= Poll;
        if (list.Status == StatusCode.Failure)
        {
            L("List 실패: " + list.Error.message);
            return;
        }
        foreach (var p in list.Result)
        {
            if (p.name.Contains("yarn") || p.name.Contains("textmeshpro") || p.name.Contains("ugui"))
            {
                L("패키지: " + p.name + " " + p.version + " " + p.source + " " + p.resolvedPath);
            }
            if (p.errors != null)
            {
                foreach (var e in p.errors) L("패키지 오류 " + p.name + ": " + e.message);
            }
        }
        L("List 끝");
    }
}
