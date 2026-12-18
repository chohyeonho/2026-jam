// temp: order 204b normal (windowed) run check of the existing build. Not for develop.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using UnityEditor;
using UnityEngine;
using Proc = System.Diagnostics.Process;
using ProcInfo = System.Diagnostics.ProcessStartInfo;

[InitializeOnLoad]
public static class BuildCheck204
{
    const string Dir = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1";
    static readonly string MarkerPath = Path.Combine(Dir, "204b.marker");
    static readonly string LogPath = Path.Combine(Dir, "204b_make.txt");
    static readonly string BuildDir = Path.Combine(Dir, "204_build");
    static readonly string ExePath = Path.Combine(BuildDir, "BeforeJam.exe");
    static readonly string PlayerLogPath = Path.Combine(Dir, "204b_player.log");
    const double WaitSeconds = 25.0;
    const int MaxGroups = 50;
    const int MaxKeywordLines = 20;
    static readonly string[] Keywords = { "Loaded scene", "VNMain", "SoundManager", "ScreenFade", "PauseMenu" };

    static bool started;
    static bool firstTickDone;
    static DateTime playerStart;
    static IntPtr hProcess = IntPtr.Zero;
    static Proc managed;
    static int pid;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct STARTUPINFO
    {
        public int cb;
        public string lpReserved;
        public string lpDesktop;
        public string lpTitle;
        public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
        public short wShowWindow;
        public short cbReserved2;
        public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct PROCESS_INFORMATION
    {
        public IntPtr hProcess;
        public IntPtr hThread;
        public int dwProcessId;
        public int dwThreadId;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool CreateProcessW(string app, StringBuilder cmd, IntPtr pa, IntPtr ta, bool inherit, uint flags, IntPtr env, string cwd, ref STARTUPINFO si, out PROCESS_INFORMATION pi);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern uint WaitForSingleObject(IntPtr h, uint ms);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool GetExitCodeProcess(IntPtr h, out uint code);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool TerminateProcess(IntPtr h, uint code);
    [DllImport("kernel32.dll")]
    static extern uint GetCurrentThreadId();
    [DllImport("user32.dll", SetLastError = true)]
    static extern IntPtr GetThreadDesktop(uint threadId);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool GetUserObjectInformationW(IntPtr h, int index, StringBuilder info, int length, out int needed);

    static BuildCheck204()
    {
        EditorApplication.delayCall += Begin;
        EditorApplication.update += FirstTick;
    }

    static void FirstTick()
    {
        if (firstTickDone) return;
        firstTickDone = true;
        EditorApplication.update -= FirstTick;
        Begin();
    }

    static void Log(string line)
    {
        try
        {
            File.AppendAllText(LogPath, DateTime.Now.ToString("HH:mm:ss") + " " + line + Environment.NewLine, new UTF8Encoding(false));
        }
        catch
        {
        }
    }

    static void Begin()
    {
        try
        {
            if (started) return;
            if (File.Exists(MarkerPath)) return;
            started = true;
            Directory.CreateDirectory(Dir);
            File.WriteAllText(MarkerPath, DateTime.Now.ToString("o"));
            Log("start, Unity " + Application.unityVersion + ", project " + Application.dataPath);
            Log("editor desktop: " + EditorDesktopName());
            Log("exe exists: " + File.Exists(ExePath) + " " + ExePath);
            StartPlayer();
        }
        catch (Exception e)
        {
            Log("EXCEPTION in begin: " + e);
            Log("DONE");
        }
    }

    static string EditorDesktopName()
    {
        try
        {
            IntPtr d = GetThreadDesktop(GetCurrentThreadId());
            var sb = new StringBuilder(256);
            int needed;
            if (GetUserObjectInformationW(d, 2, sb, sb.Capacity * 2, out needed)) return sb.ToString();
            return "unknown (error " + Marshal.GetLastWin32Error() + ")";
        }
        catch (Exception e)
        {
            return "unknown (" + e.GetType().Name + ")";
        }
    }

    static void StartPlayer()
    {
        string args = "-screen-fullscreen 0 -screen-width 960 -screen-height 540 -logFile \"" + PlayerLogPath + "\"";
        try
        {
            var si = new STARTUPINFO();
            si.cb = Marshal.SizeOf(typeof(STARTUPINFO));
            si.lpDesktop = @"winsta0\default";
            PROCESS_INFORMATION pi;
            var cmd = new StringBuilder("\"" + ExePath + "\" " + args);
            bool ok = CreateProcessW(ExePath, cmd, IntPtr.Zero, IntPtr.Zero, false, 0, IntPtr.Zero, BuildDir, ref si, out pi);
            if (ok)
            {
                hProcess = pi.hProcess;
                CloseHandle(pi.hThread);
                pid = pi.dwProcessId;
                Log("RUNCHECK started on winsta0\\default via CreateProcessW: " + ExePath + " " + args + " pid " + pid);
            }
            else
            {
                Log("CreateProcessW on winsta0\\default failed, error " + Marshal.GetLastWin32Error() + "; falling back to Process.Start (inherits the editor desktop)");
                var info = new ProcInfo
                {
                    FileName = ExePath,
                    Arguments = args,
                    WorkingDirectory = BuildDir,
                    UseShellExecute = false,
                    CreateNoWindow = false,
                };
                managed = Proc.Start(info);
                pid = managed != null ? managed.Id : 0;
                Log("RUNCHECK started via Process.Start: " + ExePath + " " + args + " pid " + pid);
            }
            playerStart = DateTime.Now;
            EditorApplication.update += WaitPlayer;
        }
        catch (Exception e)
        {
            Log("EXCEPTION in player start: " + e);
            Log("DONE");
        }
    }

    static bool Exited(out string code)
    {
        code = "n/a";
        if (hProcess != IntPtr.Zero)
        {
            if (WaitForSingleObject(hProcess, 0) != 0) return false;
            uint c;
            if (GetExitCodeProcess(hProcess, out c)) code = c.ToString();
            return true;
        }
        if (managed == null) return true;
        if (!managed.HasExited) return false;
        try { code = managed.ExitCode.ToString(); } catch { }
        return true;
    }

    static void WaitPlayer()
    {
        try
        {
            if (hProcess == IntPtr.Zero && managed == null)
            {
                EditorApplication.update -= WaitPlayer;
                Log("RUNCHECK no process");
                Finish();
                return;
            }
            double secs = (DateTime.Now - playerStart).TotalSeconds;
            string code;
            if (Exited(out code))
            {
                EditorApplication.update -= WaitPlayer;
                Log("RUNCHECK exited by itself: true, after " + secs.ToString("F1") + " s, exit code " + code);
                Finish();
                return;
            }
            if (secs < WaitSeconds) return;
            EditorApplication.update -= WaitPlayer;
            if (hProcess != IntPtr.Zero)
            {
                TerminateProcess(hProcess, 1);
                WaitForSingleObject(hProcess, 5000);
            }
            else
            {
                managed.Kill();
                managed.WaitForExit(5000);
            }
            Exited(out code);
            Log("RUNCHECK exited by itself: false, still running at " + secs.ToString("F1") + " s, killed; exit code after kill " + code);
            Finish();
        }
        catch (Exception e)
        {
            EditorApplication.update -= WaitPlayer;
            Log("EXCEPTION in player wait: " + e);
            Finish();
        }
    }

    static void Finish()
    {
        try
        {
            if (hProcess != IntPtr.Zero) { CloseHandle(hProcess); hProcess = IntPtr.Zero; }
        }
        catch (Exception e)
        {
            Log("EXCEPTION in close handle: " + e);
        }
        Analyze();
        Log("DONE");
    }

    static void Analyze()
    {
        try
        {
            if (!File.Exists(PlayerLogPath))
            {
                Log("player log missing: " + PlayerLogPath);
                return;
            }
            long total = 0, nre = 0, exc = 0, err = 0;
            var groups = new Dictionary<string, int>();
            var groupOrder = new List<string>();
            var keywordCounts = new int[Keywords.Length];
            var keywordLines = new List<string>();
            string pending = null;
            using (var fs = new FileStream(PlayerLogPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var sr = new StreamReader(fs, Encoding.UTF8, true))
            {
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    total++;
                    if (pending != null)
                    {
                        AddGroup(groups, groupOrder, pending + "\n    " + line);
                        pending = null;
                    }
                    if (line.Contains("NullReferenceException")) nre++;
                    if (line.Contains("Exception")) { exc++; pending = line; }
                    if (line.Contains("Error")) err++;
                    bool any = false;
                    for (int i = 0; i < Keywords.Length; i++)
                    {
                        if (line.Contains(Keywords[i])) { keywordCounts[i]++; any = true; }
                    }
                    if (any && keywordLines.Count < MaxKeywordLines) keywordLines.Add("L" + total + ": " + line);
                }
            }
            if (pending != null) AddGroup(groups, groupOrder, pending + "\n    (end of file)");

            Log("player log: " + PlayerLogPath + ", " + new FileInfo(PlayerLogPath).Length + " bytes");
            Log("total lines: " + total);
            Log("lines with NullReferenceException: " + nre);
            Log("lines with Exception: " + exc);
            Log("lines with Error: " + err);
            Log("distinct Exception groups (first line + next line): " + groups.Count + (groups.Count > MaxGroups ? ", first " + MaxGroups + " by count shown" : ""));
            foreach (string k in groupOrder.OrderByDescending(g => groups[g]).Take(MaxGroups))
            {
                Log("x" + groups[k] + ": " + k);
            }
            for (int i = 0; i < Keywords.Length; i++)
            {
                Log("lines with " + Keywords[i] + ": " + keywordCounts[i]);
            }
            Log("first " + MaxKeywordLines + " lines with any of Loaded scene, VNMain, SoundManager, ScreenFade, PauseMenu (" + keywordLines.Count + " shown):");
            foreach (string k in keywordLines) Log(k);
        }
        catch (Exception e)
        {
            Log("EXCEPTION in analyze: " + e);
        }
    }

    static void AddGroup(Dictionary<string, int> groups, List<string> order, string key)
    {
        int n;
        if (groups.TryGetValue(key, out n)) groups[key] = n + 1;
        else { groups[key] = 1; order.Add(key); }
    }
}
