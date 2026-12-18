using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BeforeJam.Core
{
    /// <summary>
    /// 게임 어디서나 사는 설정 일꾼. 게임이 시작될 때 스스로 뜨고 씬이 바뀌어도 산다(씬에 놓지 않는다).
    /// Alt+Enter 전체 화면은 Unity 가 스스로 처리한다(ProjectSettings 의 allowFullscreenSwitch 1). 게임 코드는 듣지 않는다.
    /// 게임 코드가 듣는 키는 F 하나(FullscreenToggleKey): 어느 플랫폼에서나 누르면 전체 화면과 창 모드가 바뀐다.
    /// 글자를 치는 입력 칸에 초점이 있을 때는 F 를 듣지 않는다. Esc 는 전체 화면일 때 창 모드로 푼다. F11 은 듣지 않는다.
    /// 화면 모드가 바뀌면(Unity 가 바꿨을 때도) GameSettings.Changed 를 알린다.
    /// 씬이 열릴 때마다 아직 묶이지 않은 AudioSource 를 효과음 그룹으로 묶는다(배경음은 SoundManager 가 스스로 묶는다).
    /// </summary>
    public sealed class GameSettingsRunner : MonoBehaviour
    {
        /// <summary>전체 화면과 창 모드를 바꾸는 키. 이 한 곳에서만 정한다.</summary>
        public const Key FullscreenToggleKey = Key.F;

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

        /// <summary>글자를 치는 입력 칸(TMP_InputField 나 InputField)에 초점이 있는지. 있으면 F 는 글자다.</summary>
        static bool TypingInTextField()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return false;
            }

            GameObject selected = eventSystem.currentSelectedGameObject;
            if (selected == null)
            {
                return false;
            }

            return selected.GetComponent<TMP_InputField>() != null || selected.GetComponent<InputField>() != null;
        }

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

            if (keyboard[FullscreenToggleKey].wasPressedThisFrame && !TypingInTextField())
            {
                GameSettings.PressScreenKey(ScreenKey.Toggle);
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                GameSettings.PressScreenKey(ScreenKey.Escape);
            }
        }
    }
}
