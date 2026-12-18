// temp: order 204 Windows build check. Not for develop.
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Proc = System.Diagnostics.Process;
using ProcInfo = System.Diagnostics.ProcessStartInfo;

[InitializeOnLoad]
public static class BuildCheck204
{
    const string Dir = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1";
    static readonly string MarkerPath = Path.Combine(Dir, "204a.marker");
    static readonly string LogPath = Path.Combine(Dir, "204a_make.txt");
    static readonly string BuildDir = Path.Combine(Dir, "204_build");
    static readonly string ExePath = Path.Combine(BuildDir, "BeforeJam.exe");
    static readonly string PlayerLogPath = Path.Combine(Dir, "204_player.log");
    const double WaitSeconds = 25.0;

    static bool started;
    static bool firstTickDone;
    static Proc player;
    static DateTime playerStart;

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
            Build();
        }
        catch (Exception e)
        {
            Log("EXCEPTION in begin: " + e);
        }
    }

    static void Build()
    {
        try
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Log("scenes (" + scenes.Length + "): " + string.Join(", ", scenes));
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = ExePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary s = report.summary;
            Log("summary.result: " + s.result);
            Log("summary.totalTime: " + s.totalTime + " (" + s.totalTime.TotalSeconds.ToString("F1") + " s)");
            Log("summary.totalSize: " + s.totalSize + " bytes");
            Log("summary.totalErrors: " + s.totalErrors);
            Log("summary.totalWarnings: " + s.totalWarnings);
            int errorCount = 0;
            foreach (BuildStep step in report.steps)
            {
                foreach (BuildStepMessage m in step.messages)
                {
                    if (m.type == LogType.Error || m.type == LogType.Exception)
                    {
                        errorCount++;
                        Log("error [" + step.name + "]: " + m.content);
                    }
                }
            }
            Log("error messages in steps: " + errorCount);
            LogFolderSize();
            if (s.result == BuildResult.Succeeded)
            {
                StartPlayer();
            }
            else
            {
                Log("RUNCHECK skipped: build did not succeed");
                Log("DONE");
            }
        }
        catch (Exception e)
        {
            Log("EXCEPTION in build: " + e);
            Log("DONE");
        }
    }

    static void LogFolderSize()
    {
        try
        {
            if (!Directory.Exists(BuildDir))
            {
                Log("build folder missing: " + BuildDir);
                return;
            }
            string[] files = Directory.GetFiles(BuildDir, "*", SearchOption.AllDirectories);
            long total = 0;
            long burst = 0;
            foreach (string f in files)
            {
                long len = new FileInfo(f).Length;
                total += len;
                if (f.IndexOf("_BurstDebugInformation_DoNotShip", StringComparison.OrdinalIgnoreCase) >= 0) burst += len;
            }
            Log("build folder: " + total + " bytes, " + files.Length + " files");
            Log("of which _BurstDebugInformation_DoNotShip: " + burst + " bytes");
            foreach (string d in Directory.GetDirectories(BuildDir))
            {
                Log("top folder: " + Path.GetFileName(d));
            }
            foreach (string f in Directory.GetFiles(BuildDir))
            {
                Log("top file: " + Path.GetFileName(f) + " " + new FileInfo(f).Length);
            }
        }
        catch (Exception e)
        {
            Log("EXCEPTION in folder size: " + e);
        }
    }

    static void StartPlayer()
    {
        try
        {
            var info = new ProcInfo
            {
                FileName = ExePath,
                Arguments = "-batchmode -nographics -logFile \"" + PlayerLogPath + "\"",
                WorkingDirectory = BuildDir,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            player = Proc.Start(info);
            playerStart = DateTime.Now;
            Log("RUNCHECK started: " + ExePath + " " + info.Arguments + " pid " + (player != null ? player.Id.ToString() : "none"));
            EditorApplication.update += WaitPlayer;
        }
        catch (Exception e)
        {
            Log("EXCEPTION in player start: " + e);
            Log("DONE");
        }
    }

    static void WaitPlayer()
    {
        try
        {
            if (player == null)
            {
                EditorApplication.update -= WaitPlayer;
                Log("RUNCHECK no process");
                Log("DONE");
                return;
            }
            double secs = (DateTime.Now - playerStart).TotalSeconds;
            if (player.HasExited)
            {
                EditorApplication.update -= WaitPlayer;
                Log("RUNCHECK exited by itself: true, after " + secs.ToString("F1") + " s, exit code " + player.ExitCode);
                Log("DONE");
                return;
            }
            if (secs < WaitSeconds) return;
            EditorApplication.update -= WaitPlayer;
            player.Kill();
            bool gone = player.WaitForExit(5000);
            string code = gone ? player.ExitCode.ToString() : "n/a";
            Log("RUNCHECK exited by itself: false, still running at " + secs.ToString("F1") + " s, killed; exit code after kill " + code);
            Log("DONE");
        }
        catch (Exception e)
        {
            EditorApplication.update -= WaitPlayer;
            Log("EXCEPTION in player wait: " + e);
            Log("DONE");
        }
    }
}
