using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace BeforeJam.Core
{
    /// <summary>
    /// 게임 어디서나 사는 설정 일꾼. 게임이 시작될 때 스스로 뜨고 씬이 바뀌어도 산다(씬에 놓지 않는다).
    /// Alt+Enter 전체 화면은 Unity 가 스스로 처리한다(ProjectSettings 의 allowFullscreenSwitch 1). 게임 코드는 듣지 않는다.
    /// Unity 가 스스로 처리하지 않는 웹 빌드에서만 여기서 Alt+Enter 를 듣는다. Esc 는 전체 화면일 때 창 모드로 푼다. F11 은 듣지 않는다.
    /// 화면 모드가 바뀌면(Unity 가 바꿨을 때도) GameSettings.Changed 를 알린다.
    /// 씬이 열릴 때마다 아직 묶이지 않은 AudioSource 를 효과음 그룹으로 묶는다(배경음은 SoundManager 가 스스로 묶는다).
    /// </summary>
    public sealed class GameSettingsRunner : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // 웹 빌드에서만: Unity 가 Alt+Enter 를 스스로 처리하지 않아서 여기서 듣는다.
        // 누른 채인 키 가운데 하나 + 누르는 키 가운데 하나. F11 은 브라우저와 겹쳐서 듣지 않는다.
        static readonly Key[] FullscreenToggleHoldKeys = { Key.LeftAlt, Key.RightAlt };
        static readonly Key[] FullscreenTogglePressKeys = { Key.Enter, Key.NumpadEnter };
#endif

        bool lastFullscreen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Spawn()
        {
            var go = new GameObject("[GameSettings]");
            DontDestroyOnLoad(go);
            go.AddComponent<GameSettingsRunner>();
        }

        void Awake()
        {
            GameSettings.Load();
            lastFullscreen = Screen.fullScreen;
            SceneManager.sceneLoaded += OnSceneLoaded;
            RouteLooseSources();
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            RouteLooseSources();
        }

        static void RouteLooseSources()
        {
            var sources = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var source in sources)
            {
                if (source != null && source.GetComponent<VolumeBoost>() == null)
                {
                    GameSettings.Route(source, SoundChannel.Sfx);
                }
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        /// <summary>누른 채인 키가 하나라도 있고(목록이 비면 묻지 않는다) 누르는 키가 이 프레임에 눌렸는지.</summary>
        static bool FullscreenTogglePressed(Keyboard keyboard)
        {
            bool held = FullscreenToggleHoldKeys.Length == 0;
            foreach (Key key in FullscreenToggleHoldKeys)
            {
                held |= keyboard[key].isPressed;
            }

            if (!held)
            {
                return false;
            }

            foreach (Key key in FullscreenTogglePressKeys)
            {
                if (keyboard[key].wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }
#endif

        void Update()
        {
            // Unity 가 Alt+Enter 로 스스로 바꿨을 때도 설정 창이 따라 읽게, 화면 모드가 바뀐 프레임에 알린다.
            bool fullscreenNow = Screen.fullScreen;
            if (fullscreenNow != lastFullscreen)
            {
                lastFullscreen = fullscreenNow;
                GameSettings.NotifyScreenChanged();
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            if (FullscreenTogglePressed(keyboard))
            {
                GameSettings.PressScreenKey(ScreenKey.Toggle);
                return;
            }
#endif

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                GameSettings.PressScreenKey(ScreenKey.Escape);
            }
        }
    }
}
