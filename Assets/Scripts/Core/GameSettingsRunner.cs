using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace BeforeJam.Core
{
    /// <summary>
    /// 게임 어디서나 사는 설정 일꾼. 게임이 시작될 때 스스로 뜨고 씬이 바뀌어도 산다(씬에 놓지 않는다).
    /// Alt+Enter 를 누르면 전체 화면, Alt+Enter 를 다시 누르거나 Esc 를 누르면 창 모드(Esc 는 전체 화면일 때만 듣는다). F11 은 듣지 않는다.
    /// 씬이 열릴 때마다 아직 묶이지 않은 AudioSource 를 효과음 그룹으로 묶는다(배경음은 SoundManager 가 스스로 묶는다).
    /// </summary>
    public sealed class GameSettingsRunner : MonoBehaviour
    {
        // 전체 화면을 뒤집는 단축키는 여기 한 곳에서만 정한다: 누른 채인 키 가운데 하나 + 누르는 키 가운데 하나.
        // 지금은 Alt+Enter. F11 은 웹 빌드에서 브라우저와 겹쳐서 듣지 않는다.
        // Unity 가 Alt+Enter 를 스스로 처리하지 않게 ProjectSettings 의 allowFullscreenSwitch 는 0 이다.
        static readonly Key[] FullscreenToggleHoldKeys = { Key.LeftAlt, Key.RightAlt };
        static readonly Key[] FullscreenTogglePressKeys = { Key.Enter, Key.NumpadEnter };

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

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (FullscreenTogglePressed(keyboard))
            {
                GameSettings.PressScreenKey(ScreenKey.Toggle);
            }
            else if (keyboard.escapeKey.wasPressedThisFrame)
            {
                GameSettings.PressScreenKey(ScreenKey.Escape);
            }
        }
    }
}
