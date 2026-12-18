using System;
using UnityEngine;

namespace BeforeJam.Core
{
    /// <summary>전체 화면 단축키로 들어온 키. Toggle 이 어느 키인지는 GameSettingsRunner 의 상수가 정한다.</summary>
    public enum ScreenKey
    {
        Toggle,
        Escape
    }

    /// <summary>
    /// 설정의 속(화면 없음). 소리 크기 셋(전체, 배경음, 효과음. 0~200%, 기본 100%)과 전체 화면.
    /// 설정 창은 MasterPercent, BgmPercent, SfxPercent 를 읽고 쓰고, IsFullscreen 을 읽고 SetFullscreen 이나 ToggleFullscreen 을 부른다.
    /// 소리 크기는 PlayerPrefs 에 남고, 쓰면 곧바로 들린다(VolumeBoost 가 표본에 배율을 곱한다. 200% 는 진폭 두 배).
    /// 100% 는 배율 1 이라 지금 들리는 크기 그대로다.
    /// </summary>
    public static class GameSettings
    {
        public const int MinPercent = 0;
        public const int MaxPercent = 200;
        public const int DefaultPercent = 100;
        public const float SilentDb = -80f;
        public const string MasterKey = "settings.volume.master";
        public const string BgmKey = "settings.volume.bgm";
        public const string SfxKey = "settings.volume.sfx";
        public const int MaxWindowWidth = 1920;
        public const int MaxWindowHeight = 1080;

        static bool loaded;
        static int masterPercent = DefaultPercent;
        static int bgmPercent = DefaultPercent;
        static int sfxPercent = DefaultPercent;

        // 오디오 스레드가 읽는 배율(전체 × 그룹).
        static volatile float masterGain = 1f;
        static volatile float bgmGain = 1f;
        static volatile float sfxGain = 1f;

        static bool hasScreenTarget;
        static bool screenTarget;
        static int screenTargetFrame;

        /// <summary>소리 크기나 화면 모드가 바뀌면 불린다.</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            loaded = false;
            hasScreenTarget = false;
            Changed = null;
        }

        // ---------- 순수 함수 ----------

        public static int ClampPercent(int percent)
        {
            return Mathf.Clamp(percent, MinPercent, MaxPercent);
        }

        /// <summary>퍼센트(0~200)를 진폭 배율(0~2)로.</summary>
        public static float PercentToGain(int percent)
        {
            return ClampPercent(percent) / 100f;
        }

        /// <summary>퍼센트(0~200)를 dB 로: 100 은 0 dB, 200 은 약 +6.02 dB, 0 은 무음(-80 dB).</summary>
        public static float PercentToDb(int percent)
        {
            int p = ClampPercent(percent);
            if (p <= 0)
            {
                return SilentDb;
            }

            return Mathf.Max(SilentDb, 20f * Mathf.Log10(p / 100f));
        }

        /// <summary>한 그룹의 소리에 곱해지는 배율: 전체 × 그룹.</summary>
        public static float CombinedGain(int masterPercentValue, int groupPercentValue)
        {
            return PercentToGain(masterPercentValue) * PercentToGain(groupPercentValue);
        }

        /// <summary>지금 전체 화면인지와 누른 키로 다음 상태를 정한다. 뒤집는 키(Toggle)는 뒤집고, Esc 는 전체 화면을 풀기만 한다.</summary>
        public static bool NextFullscreen(bool fullscreenNow, ScreenKey key)
        {
            if (key == ScreenKey.Toggle)
            {
                return !fullscreenNow;
            }

            return false;
        }

        /// <summary>
        /// 창 모드로 풀릴 때의 창 크기. 모니터가 1920x1080 보다 크면 1920x1080,
        /// 아니면 모니터의 80% 안에 드는 16:9(짝수 픽셀). 1920x1080 을 넘지 않는다.
        /// </summary>
        public static Vector2Int WindowedSize(int displayWidth, int displayHeight)
        {
            if (displayWidth > MaxWindowWidth && displayHeight > MaxWindowHeight)
            {
                return new Vector2Int(MaxWindowWidth, MaxWindowHeight);
            }

            float maxW = Mathf.Min(displayWidth, MaxWindowWidth) * 0.8f;
            float maxH = Mathf.Min(displayHeight, MaxWindowHeight) * 0.8f;
            float w = Mathf.Min(maxW, maxH * 16f / 9f);
            int width = Mathf.Max(640, Mathf.FloorToInt(w / 2f) * 2);
            int height = Mathf.Max(360, Mathf.FloorToInt(width * 9f / 16f / 2f) * 2);
            return new Vector2Int(width, height);
        }

        // ---------- 소리 크기 ----------

        public static int MasterPercent
        {
            get { return GetPercent(SoundChannel.Master); }
            set { SetPercent(SoundChannel.Master, value); }
        }

        public static int BgmPercent
        {
            get { return GetPercent(SoundChannel.Bgm); }
            set { SetPercent(SoundChannel.Bgm, value); }
        }

        public static int SfxPercent
        {
            get { return GetPercent(SoundChannel.Sfx); }
            set { SetPercent(SoundChannel.Sfx, value); }
        }

        public static int GetPercent(SoundChannel channel)
        {
            Load();
            switch (channel)
            {
                case SoundChannel.Bgm: return bgmPercent;
                case SoundChannel.Sfx: return sfxPercent;
                default: return masterPercent;
            }
        }

        /// <summary>값을 넣고 PlayerPrefs 에 적고 곧바로 적용한다.</summary>
        public static void SetPercent(SoundChannel channel, int percent)
        {
            Load();
            percent = ClampPercent(percent);
            switch (channel)
            {
                case SoundChannel.Bgm: bgmPercent = percent; PlayerPrefs.SetInt(BgmKey, percent); break;
                case SoundChannel.Sfx: sfxPercent = percent; PlayerPrefs.SetInt(SfxKey, percent); break;
                default: masterPercent = percent; PlayerPrefs.SetInt(MasterKey, percent); break;
            }

            Apply();
            Changed?.Invoke();
        }

        /// <summary>PlayerPrefs 를 디스크에 쓴다(설정 창을 닫을 때 부르면 된다. 끌 때도 저절로 쓰인다).</summary>
        public static void Save()
        {
            PlayerPrefs.Save();
        }

        /// <summary>PlayerPrefs 에서 한 번 읽는다. 읽기와 쓰기 길이 스스로 부른다.</summary>
        public static void Load()
        {
            if (loaded)
            {
                return;
            }

            loaded = true;
            masterPercent = ClampPercent(PlayerPrefs.GetInt(MasterKey, DefaultPercent));
            bgmPercent = ClampPercent(PlayerPrefs.GetInt(BgmKey, DefaultPercent));
            sfxPercent = ClampPercent(PlayerPrefs.GetInt(SfxKey, DefaultPercent));
            Apply();
        }

        static void Apply()
        {
            masterGain = PercentToGain(masterPercent);
            bgmGain = CombinedGain(masterPercent, bgmPercent);
            sfxGain = CombinedGain(masterPercent, sfxPercent);
        }

        /// <summary>그 그룹의 소리에 지금 곱하는 배율(전체 × 그룹). 오디오 스레드에서 읽어도 된다.</summary>
        public static float GainFor(SoundChannel channel)
        {
            switch (channel)
            {
                case SoundChannel.Bgm: return bgmGain;
                case SoundChannel.Sfx: return sfxGain;
                default: return masterGain;
            }
        }

        /// <summary>이 AudioSource 의 소리를 그 그룹으로 묶는다(같은 오브젝트에 VolumeBoost 를 붙인다).</summary>
        public static void Route(AudioSource source, SoundChannel channel)
        {
            if (source == null)
            {
                return;
            }

            var boost = source.GetComponent<VolumeBoost>();
            if (boost == null)
            {
                boost = source.gameObject.AddComponent<VolumeBoost>();
            }

            boost.channel = channel;
        }

        /// <summary>부모 아래 새 오브젝트에 그 그룹으로 묶인 AudioSource 를 만든다(필터가 소스마다 따로 걸리게 오브젝트를 나눈다).</summary>
        public static AudioSource NewSource(Transform parent, string name, SoundChannel channel)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var source = go.AddComponent<AudioSource>();
            Route(source, channel);
            return source;
        }

        // ---------- 전체 화면 ----------

        /// <summary>지금 전체 화면인지. 방금 바꿨으면(화면이 따라오기 전 두 프레임) 바꾼 값을 답한다.</summary>
        public static bool IsFullscreen
        {
            get
            {
                if (hasScreenTarget && Time.frameCount - screenTargetFrame <= 2)
                {
                    return screenTarget;
                }

                return Screen.fullScreen;
            }
        }

        /// <summary>전체 화면(테두리 없는 전체 창)으로, 또는 창 모드(WindowedSize 크기)로 바꾼다.</summary>
        public static void SetFullscreen(bool fullscreen)
        {
            int displayW = Display.main != null ? Display.main.systemWidth : Screen.currentResolution.width;
            int displayH = Display.main != null ? Display.main.systemHeight : Screen.currentResolution.height;
            if (fullscreen)
            {
                Screen.SetResolution(displayW, displayH, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Vector2Int size = WindowedSize(displayW, displayH);
                Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
            }

            hasScreenTarget = true;
            screenTarget = fullscreen;
            screenTargetFrame = Time.frameCount;
            Changed?.Invoke();
        }

        static int escapeUsedFrame = -1;

        /// <summary>이 프레임의 Esc 를 전체 화면을 푸는 데 썼으면 참.</summary>
        public static bool EscapeUsedThisFrame => escapeUsedFrame == Time.frameCount;

        /// <summary>
        /// Esc 누름이 일시 정지 메뉴를 여닫아도 되는지. 전체 화면일 때의 Esc 는 창 모드로 푸는 일만 하므로,
        /// 지금 전체 화면이거나 이 프레임의 Esc 가 이미 전체 화면을 푸는 데 쓰였으면 거짓이다(누가 먼저 도는지에 기대지 않는다).
        /// </summary>
        public static bool EscapeOpensPause(bool fullscreenNow, bool escapeUsedThisFrame)
        {
            return !fullscreenNow && !escapeUsedThisFrame;
        }

        public static void ToggleFullscreen()
        {
            SetFullscreen(!IsFullscreen);
        }

        /// <summary>단축키 하나를 받아 상태가 달라질 때만 바꾼다. 창 모드의 Esc 는 아무것도 하지 않는다.</summary>
        public static void PressScreenKey(ScreenKey key)
        {
            bool now = IsFullscreen;
            bool next = NextFullscreen(now, key);
            if (key == ScreenKey.Escape && now)
            {
                escapeUsedFrame = Time.frameCount;
            }

            if (next != now)
            {
                SetFullscreen(next);
            }
        }
    }
}
