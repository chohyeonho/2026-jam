// The play bot: plays a BotScript in editor play mode through a virtual keyboard, the real input path, and writes what it saw.
// Sources (copied as method and values):
// - C:\Users\robor\Documents\GitHub\DJ\.wiki\engineering\wiki\references\플레이 상태 재현 방식.md:26-28 ('봇의 규약':
//   input only, no teleport or completing calls; AddDevice<Keyboard> and MakeCurrent, QueueStateEvent; on letting go remove the
//   virtual device and MakeCurrent the original; the goal is one piece of evidence)
// - C:\Users\robor\Documents\GitHub\DJ\.wiki\engineering\wiki\references\Unity 확인 영상과 가상 입력.md:25-28 (a state event
//   before each update when the frame number changed; hold for game time, not frames)
// - C:\Users\robor\Documents\GitHub\DJ\tmp\orca_unity_session.json:16 (notes_input: CanRunInBackground via m_DeviceFlags, a
//   DontSave copy of InputSystem.settings with AllDeviceInputAlwaysGoesToGameView and IgnoreFocus, never write the native
//   Keyboard, set Application.runInBackground back)
// - Dojuck UnityProbeGame (C:\Users\robor\Documents\GitHub\DJ\tmp\1204_워커_배정\상주\patches\261209-050632_probe07.patch:2774-2855,
//   Assets/Game/Probe/UnityProbeGame.cs): a named keyboard of its own, QueueStateEvent(new KeyboardState(key)) to hold,
//   new KeyboardState() to let go, RemoveDevice when done
// - Dojuck C:\Users\robor\Documents\GitHub\DJ\Dojuck\Assets\Game\Tests\PlayMode\InputActionsSourceTests.cs:29 (AddDevice<Keyboard>)
using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace EditorBot
{
    /// <summary>Starts a bot run and hands it on across the domain reload of entering play mode.</summary>
    [InitializeOnLoad]
    public static class PlayBot
    {
        /// <summary>The folder a result goes to when no result path is given, under the project and ignored by git.</summary>
        public const string DefaultResultFolder = "Logs/PlayBot";

        private const string KeyScript = "PlayBot.Script";
        private const string KeyResult = "PlayBot.Result";
        private const string KeyExitPlay = "PlayBot.ExitPlay";
        private const string KeyQuit = "PlayBot.Quit";
        private const string KeyExitCode = "PlayBot.ExitCode";
        private const string KeyPreviousStart = "PlayBot.PreviousStartScene";

        private static BotRun _run;

        static PlayBot()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        /// <summary>Runs the BotScript selected in the Project window, staying in play mode at its end so a person goes on from there.</summary>
        [MenuItem("Tools/Play Bot/Run Selected Script")]
        private static void RunSelected()
        {
            Run(AssetDatabase.GetAssetPath(Selection.activeObject), null, false);
        }

        [MenuItem("Tools/Play Bot/Run Selected Script", true)]
        private static bool CanRunSelected()
        {
            return Selection.activeObject is BotScript && !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        /// <summary>Runs a script and leaves play mode at its end; the entry point for a pipeline eval or other editor code.</summary>
        /// <param name="scriptPath">The BotScript asset path, such as Assets/ScriptableObjects/Bot/SampleKeyPress.asset.</param>
        public static void Run(string scriptPath)
        {
            Run(scriptPath, null, true);
        }

        /// <summary>Runs a script: sets its start scene, enters play mode, and plays it there.</summary>
        /// <param name="scriptPath">The BotScript asset path.</param>
        /// <param name="resultPath">The result file, relative to the project or full; Logs/PlayBot/&lt;script&gt;.txt when null or empty.</param>
        /// <param name="exitPlayModeWhenDone">true leaves play mode once the result is written.</param>
        public static void Run(string scriptPath, string resultPath, bool exitPlayModeWhenDone)
        {
            if (string.IsNullOrEmpty(resultPath))
            {
                resultPath = DefaultResultFolder + "/" + Path.GetFileNameWithoutExtension(scriptPath ?? "none") + ".txt";
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                WriteResult(resultPath, "result: failure\nscript: " + scriptPath + "\nreason: the editor was already in play mode\n");
                return;
            }

            BotScript script = AssetDatabase.LoadAssetAtPath<BotScript>(scriptPath ?? "");
            if (script == null)
            {
                WriteResult(resultPath, "result: failure\nscript: " + scriptPath + "\nreason: no BotScript at this path\n");
                SessionState.SetInt(KeyExitCode, 1);
                QuitIfAsked();
                return;
            }

            SessionState.SetString(KeyScript, scriptPath);
            SessionState.SetString(KeyResult, resultPath);
            SessionState.SetBool(KeyExitPlay, exitPlayModeWhenDone);
            SceneAsset previous = EditorSceneManager.playModeStartScene;
            SessionState.SetString(KeyPreviousStart, previous == null ? "" : AssetDatabase.GetAssetPath(previous));
            if (!string.IsNullOrEmpty(script.startScene))
            {
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(script.startScene);
            }

            Debug.Log("[PlayBot] entering play mode for " + scriptPath);
            EditorApplication.EnterPlaymode();
        }

        /// <summary>The batch entry: -executeMethod EditorBot.PlayBot.RunFromCommandLine -botScript &lt;asset path&gt; [-botResult &lt;file&gt;]; quits the editor at the end, 0 on success.</summary>
        public static void RunFromCommandLine()
        {
            string[] args = Environment.GetCommandLineArgs();
            string script = null;
            string result = null;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-botScript")
                {
                    script = args[i + 1];
                }
                else if (args[i] == "-botResult")
                {
                    result = args[i + 1];
                }
            }

            SessionState.SetBool(KeyQuit, true);
            SessionState.SetInt(KeyExitCode, 1);
            Run(script, result, true);
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                string scriptPath = SessionState.GetString(KeyScript, "");
                if (scriptPath.Length == 0)
                {
                    return;
                }

                SessionState.EraseString(KeyScript);
                BotScript script = AssetDatabase.LoadAssetAtPath<BotScript>(scriptPath);
                _run = new BotRun(script, scriptPath, SessionState.GetString(KeyResult, ""), SessionState.GetBool(KeyExitPlay, true), Finished);
                _run.Start();
            }
            else if (change == PlayModeStateChange.ExitingPlayMode && _run != null)
            {
                _run.Stop("play mode ended before the last evidence was seen");
            }
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                QuitIfAsked();
            }
        }

        private static void Finished(bool success)
        {
            _run = null;
            SessionState.SetInt(KeyExitCode, success ? 0 : 1);
            string previous = SessionState.GetString(KeyPreviousStart, "");
            EditorSceneManager.playModeStartScene = previous.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
        }

        private static void QuitIfAsked()
        {
            if (!SessionState.GetBool(KeyQuit, false))
            {
                return;
            }

            SessionState.EraseBool(KeyQuit);
            EditorApplication.Exit(SessionState.GetInt(KeyExitCode, 1));
        }

        /// <summary>Writes a result file, making its folder, and logs where it went.</summary>
        internal static void WriteResult(string resultPath, string text)
        {
            string full = Path.GetFullPath(resultPath);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllText(full, text, new UTF8Encoding(false));
            Debug.Log("[PlayBot] result written to " + full + "\n" + text);
        }
    }

    /// <summary>One run in play mode: presses keys on its own keyboard, watches for evidence, and puts everything back at its end.</summary>
    internal sealed class BotRun
    {
        private const string KeyboardName = "PlayBotKeyboard";

        private readonly BotScript _script;
        private readonly string _scriptPath;
        private readonly string _resultPath;
        private readonly bool _exitPlay;
        private readonly Action<bool> _finished;
        private readonly StringBuilder _log = new StringBuilder();

        private Keyboard _keyboard;
        private Keyboard _previousKeyboard;
        private InputSettings _originalSettings;
        private InputSettings _settingsCopy;
        private bool _settingsChanged;
        private bool _oldRunInBackground;
        private bool _runInBackgroundChanged;
        private bool _done;
        private int _lastFrame = -1;
        private int _step;
        private bool _stepStarted;
        private bool _pressing;
        private float _stepStartGame;
        private double _stepStartReal;
        private float _startGame;
        private double _startReal;
        private int _startFrame;
        private string _lastSeen = "";

        public BotRun(BotScript script, string scriptPath, string resultPath, bool exitPlay, Action<bool> finished)
        {
            _script = script;
            _scriptPath = scriptPath;
            _resultPath = string.IsNullOrEmpty(resultPath) ? PlayBot.DefaultResultFolder + "/bot.txt" : resultPath;
            _exitPlay = exitPlay;
            _finished = finished;
        }

        public void Start()
        {
            _startGame = Time.time;
            _startReal = Time.realtimeSinceStartupAsDouble;
            _startFrame = Time.frameCount;
            Line("start: scene " + SceneManager.GetActiveScene().name + ", editor focused " + InternalEditorUtility.isApplicationActive);
            if (_script == null || _script.steps == null || _script.steps.Count == 0)
            {
                Finish(false, "the script has no steps", false);
                return;
            }

            // Input in an unfocused editor: a DontSave copy of the settings, so the project's settings asset is never changed.
            // The Input System's InputManager.settings setter destroys the settings it replaces when they are HideAndDontSave, the
            // temporary ones it makes when the project has no settings asset; so a project asset is kept as it is to set back, and
            // temporary settings are kept as a DontSave copy of their own values, made before they are replaced.
            InputSettings current = InputSystem.settings;
            if (EditorUtility.IsPersistent(current))
            {
                _originalSettings = current;
            }
            else
            {
                _originalSettings = Object.Instantiate(current);
                _originalSettings.hideFlags = HideFlags.HideAndDontSave;
            }

            _settingsCopy = Object.Instantiate(current);
            _settingsCopy.hideFlags = HideFlags.HideAndDontSave;
            _settingsCopy.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _settingsCopy.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = _settingsCopy;
            _settingsChanged = true;

            // Writes PlayerSettings.runInBackground in editor play, so it is set back at the end before anything saves it.
            _oldRunInBackground = Application.runInBackground;
            _runInBackgroundChanged = true;
            Application.runInBackground = true;

            // A keyboard of the bot's own: the native one is never written, so no key stays held on it.
            _previousKeyboard = Keyboard.current;
            _keyboard = InputSystem.AddDevice<Keyboard>(KeyboardName);
            Line("virtual keyboard " + _keyboard.name + " added, CanRunInBackground " + (MarkCanRunInBackground(_keyboard) ? "set" : "field not found"));
            _keyboard.MakeCurrent();

            InputSystem.onBeforeUpdate += Tick;
        }

        /// <summary>Ends the run as a failure from outside, such as when play mode is left by hand.</summary>
        public void Stop(string reason)
        {
            Finish(false, reason, false);
        }

        private void Tick()
        {
            // Once per frame, before the player's input update; the editor's own input updates are left alone.
            if (_done || InputState.currentUpdateType == InputUpdateType.Editor || Time.frameCount == _lastFrame)
            {
                return;
            }

            _lastFrame = Time.frameCount;
            BotStep step = _script.steps[_step];
            float game = Time.time;
            double real = Time.realtimeSinceStartupAsDouble;
            if (!_stepStarted)
            {
                _stepStarted = true;
                _stepStartGame = game;
                _stepStartReal = real;
                _pressing = step.key != Key.None;
                Line("step " + (_step + 1) + "/" + _script.steps.Count + " " + step.note + (_pressing ? ": press " + step.key : ""));
            }

            if (_pressing && game - _stepStartGame >= step.holdSeconds)
            {
                _pressing = false;
                Line("let go " + step.key + " after " + F(game - _stepStartGame) + " s of game time");
            }

            InputSystem.QueueStateEvent(_keyboard, _pressing ? new KeyboardState(step.key) : new KeyboardState());

            bool seen = Seen(step);
            if (seen || (step.evidence == BotEvidence.None && !_pressing))
            {
                if (_pressing)
                {
                    _pressing = false;
                    InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
                    Line("let go " + step.key + " at the evidence");
                }

                Line("step " + (_step + 1) + " done: " + (step.evidence == BotEvidence.None ? "no evidence asked" : _lastSeen) + " at " + F(game - _startGame) + " s game, frame " + Time.frameCount);
                _step++;
                _stepStarted = false;
                if (_step == _script.steps.Count)
                {
                    Finish(true, "every step's evidence was seen", true);
                }

                return;
            }

            if (real - _stepStartReal >= step.timeoutSeconds)
            {
                Finish(false, "step " + (_step + 1) + " timed out after " + F((float)(real - _stepStartReal)) + " s; last seen: " + _lastSeen, true);
            }
        }

        private bool Seen(BotStep step)
        {
            switch (step.evidence)
            {
                case BotEvidence.Scene:
                    for (int i = 0; i < SceneManager.sceneCount; i++)
                    {
                        Scene scene = SceneManager.GetSceneAt(i);
                        if (scene.isLoaded && scene.name == step.sceneName)
                        {
                            _lastSeen = "scene " + scene.name + " loaded";
                            return true;
                        }
                    }

                    _lastSeen = "scene " + step.sceneName + " not loaded; active " + SceneManager.GetActiveScene().name;
                    return false;
                case BotEvidence.Value:
                    return ValueSeen(step);
                default:
                    return false;
            }
        }

        // Reads, never writes: the bot only observes the live state.
        private bool ValueSeen(BotStep step)
        {
            const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (MonoBehaviour behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                Type type = behaviour.GetType();
                if (type.Name != step.valueType && type.FullName != step.valueType)
                {
                    continue;
                }

                object value = null;
                PropertyInfo property = type.GetProperty(step.valueMember, Flags);
                if (property != null)
                {
                    value = property.GetValue(behaviour);
                }
                else
                {
                    FieldInfo field = type.GetField(step.valueMember, Flags);
                    if (field == null)
                    {
                        _lastSeen = type.FullName + " has no field or property " + step.valueMember;
                        return false;
                    }

                    value = field.GetValue(behaviour);
                }

                string text = Convert.ToString(value, CultureInfo.InvariantCulture);
                _lastSeen = type.FullName + "." + step.valueMember + " = " + text + " (expected " + step.expected + ") on " + behaviour.gameObject.name;
                if (text == step.expected)
                {
                    return true;
                }
            }

            if (_lastSeen.Length == 0)
            {
                _lastSeen = "no " + step.valueType + " in the loaded scenes";
            }

            return false;
        }

        private void Finish(bool success, string reason, bool fromTick)
        {
            if (_done)
            {
                return;
            }

            _done = true;
            InputSystem.onBeforeUpdate -= Tick;
            if (_keyboard != null)
            {
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            }

            string text = "result: " + (success ? "success" : "failure") + "\n"
                + "script: " + _scriptPath + "\n"
                + "reason: " + reason + "\n"
                + "evidence: " + (_lastSeen.Length == 0 ? "none" : _lastSeen) + "\n"
                + "seconds_real: " + F((float)(Time.realtimeSinceStartupAsDouble - _startReal)) + "\n"
                + "seconds_game: " + F(Time.time - _startGame) + "\n"
                + "frames: " + (Time.frameCount - _startFrame) + "\n";

            // Devices and settings are put back outside the input update, then the result is written.
            if (fromTick)
            {
                EditorApplication.delayCall += () => Restore(success, text);
            }
            else
            {
                Restore(success, text);
            }
        }

        private void Restore(bool success, string text)
        {
            if (_keyboard != null)
            {
                InputSystem.RemoveDevice(_keyboard);
                Line("virtual keyboard removed");
                _keyboard = null;
            }

            if (_previousKeyboard != null && _previousKeyboard.added)
            {
                _previousKeyboard.MakeCurrent();
            }

            // Each is set back on its own, so one that cannot be never keeps another as the bot left it; the line is always written.
            string settingsRestored = "input settings not changed";
            if (_settingsChanged)
            {
                if (_originalSettings != null)
                {
                    // The setter destroys the bot's HideAndDontSave copy itself; it is destroyed here only when it still stands.
                    bool asset = EditorUtility.IsPersistent(_originalSettings);
                    InputSystem.settings = _originalSettings;
                    settingsRestored = "input settings restored from " + (asset ? "the project asset " + AssetDatabase.GetAssetPath(_originalSettings) : "a DontSave copy of the temporary settings")
                        + " (background " + InputSystem.settings.backgroundBehavior + ", editor play input " + InputSystem.settings.editorInputBehaviorInPlayMode + ")";
                }
                else
                {
                    settingsRestored = "input settings not restored: the kept settings were destroyed";
                }

                if (_settingsCopy != null && !ReferenceEquals(InputSystem.settings, _settingsCopy))
                {
                    Object.DestroyImmediate(_settingsCopy);
                }

                _settingsCopy = null;
                _settingsChanged = false;
            }

            string runRestored = "runInBackground not changed";
            if (_runInBackgroundChanged)
            {
                Application.runInBackground = _oldRunInBackground;
                _runInBackgroundChanged = false;
                runRestored = "runInBackground restored to " + Application.runInBackground;
            }

            Line("restored: " + settingsRestored + "; " + runRestored);

            PlayBot.WriteResult(_resultPath, text + "log:\n" + _log);
            if (success)
            {
                Debug.Log("[PlayBot] success: " + _scriptPath);
            }
            else
            {
                Debug.LogError("[PlayBot] failure: " + _scriptPath);
            }

            _finished(success);
            if (_exitPlay && EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
        }

        // The device's own flag, internal in the Input System, so an unfocused editor still takes its events.
        private static bool MarkCanRunInBackground(InputDevice device)
        {
            FieldInfo field = typeof(InputDevice).GetField("m_DeviceFlags", BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null || !field.FieldType.IsEnum)
            {
                return false;
            }

            Type type = field.FieldType;
            long flags = Convert.ToInt64(field.GetValue(device), CultureInfo.InvariantCulture);
            bool any = false;
            foreach (string name in new[] { "CanRunInBackground", "CanRunInBackgroundHasBeenQueried" })
            {
                if (Enum.IsDefined(type, name))
                {
                    flags |= Convert.ToInt64(Enum.Parse(type, name), CultureInfo.InvariantCulture);
                    any = true;
                }
            }

            field.SetValue(device, Enum.ToObject(type, flags));
            return any;
        }

        private void Line(string text)
        {
            _log.Append("  ").Append(F((float)(Time.realtimeSinceStartupAsDouble - _startReal))).Append(" s: ").Append(text).Append('\n');
        }

        private static string F(float seconds)
        {
            return seconds.ToString("0.000", CultureInfo.InvariantCulture);
        }
    }
}
