using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace BeforeJam.Core
{
    /// <summary>
    /// 게임 어디서나 사는 설정 일꾼. 게임이 시작될 때 스스로 뜨고 씬이 바뀌어도 산다(씬에 놓지 않는다).
    /// F11 을 누르면 전체 화면, F11 을 다시 누르거나 Esc 를 누르면 창 모드(Esc 는 전체 화면일 때만 듣는다).
    /// 씬이 열릴 때마다 아직 묶이지 않은 AudioSource 를 효과음 그룹으로 묶는다(배경음은 SoundManager 가 스스로 묶는다).
    /// </summary>
    public sealed class GameSettingsRunner : MonoBehaviour
    {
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

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.f11Key.wasPressedThisFrame)
            {
                GameSettings.PressScreenKey(ScreenKey.F11);
            }
            else if (keyboard.escapeKey.wasPressedThisFrame)
            {
                GameSettings.PressScreenKey(ScreenKey.Escape);
            }
        }
    }
}
