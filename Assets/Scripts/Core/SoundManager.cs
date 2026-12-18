using DG.Tweening;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace BeforeJam.Core
{
    public enum SoundChannel
    {
        Master,
        Bgm,
        Sfx
    }

    /// <summary>
    /// 씬이 바뀌어도 사는 소리 관리자. 실행 때 스스로 만들어진다(씬에 두지 않는다).
    /// 배경음: PlayBgm(clip) — 같은 곡이면 잇고, 다른 곡이면 짧게 넘긴다(DOTween, unscaled).
    /// 효과음: PlaySfx(clip).
    /// 볼륨: SetVolume(channel, 0~1) — 저장하지 않는다. 저장되는 소리 크기 설정은 GameSettings(설정 창)에 있다.
    /// 믹서(Resources/Audio/GameMixer, 노출 매개변수 MasterVolume, BGMVolume, SFXVolume)가 있으면 dB로 넣고,
    /// 없으면 AudioSource 볼륨으로 Master, BGM, SFX를 나눈다.
    /// </summary>
    public sealed class SoundManager : MonoBehaviour
    {
        public const string ConfigResourcePath = "Audio/SoundConfig";
        public const string MixerResourcePath = "Audio/GameMixer";
        public const string MasterParam = "MasterVolume";
        public const string BgmParam = "BGMVolume";
        public const string SfxParam = "SFXVolume";

        static SoundManager instance;
        static bool quitting;

        SoundConfig config;
        AudioMixer mixer;
        readonly AudioSource[] bgmSources = new AudioSource[2];
        readonly float[] bgmFade = new float[2];
        float bgmDuck = 1f;
        readonly Tween[] bgmTweens = new Tween[2];
        int currentBgm;
        AudioSource sfxSource;
        float masterVolume = 1f;
        float bgmVolume = 1f;
        float sfxVolume = 1f;
        AudioClip toneBgm;
        AudioClip toneSfx;

        public static SoundManager Instance
        {
            get
            {
                Ensure();
                return instance;
            }
        }

        /// <summary>믹서 에셋을 찾아 그것으로 나누고 있는지.</summary>
        public static bool UsesMixer
        {
            get
            {
                var m = Instance;
                return m != null && m.mixer != null;
            }
        }

        public static SoundConfig Config
        {
            get
            {
                var m = Instance;
                return m != null ? m.config : null;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            quitting = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Application.quitting -= OnQuitting;
            Application.quitting += OnQuitting;
            Ensure();
        }

        static void OnQuitting()
        {
            quitting = true;
            PlayerPrefs.Save();
        }

        static void Ensure()
        {
            if (instance != null || quitting)
            {
                return;
            }

            var go = new GameObject("[SoundManager]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SoundManager>();
            instance.Setup();
        }

        void Setup()
        {
            config = Resources.Load<SoundConfig>(ConfigResourcePath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SoundConfig>();
            }

            mixer = config.mixer != null ? config.mixer : Resources.Load<AudioMixer>(MixerResourcePath);
            AudioMixerGroup bgmGroup = null;
            AudioMixerGroup sfxGroup = null;
            if (mixer != null)
            {
                bgmGroup = FindGroup("BGM");
                sfxGroup = FindGroup("SFX");
            }

            for (int i = 0; i < bgmSources.Length; i++)
            {
                var src = GameSettings.NewSource(transform, "Bgm" + i, SoundChannel.Bgm);
                src.playOnAwake = false;
                src.loop = true;
                src.spatialBlend = 0f;
                src.outputAudioMixerGroup = bgmGroup;
                bgmSources[i] = src;
                bgmFade[i] = 0f;
            }

            sfxSource = GameSettings.NewSource(transform, "Sfx", SoundChannel.Sfx);
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;
            sfxSource.outputAudioMixerGroup = sfxGroup;

            // 예전 저장 키(sound.volume.*)는 읽지 않는다. 소리 크기 설정은 GameSettings(설정 창)에 있다.
            masterVolume = config.defaultMaster;
            bgmVolume = config.defaultBgm;
            sfxVolume = config.defaultSfx;
            ApplyVolumes();


            SceneManager.sceneLoaded += OnSceneLoaded;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded)
                {
                    OnSceneLoaded(scene, LoadSceneMode.Additive);
                }
            }
        }

        void Start()
        {
            // 믹서의 SetFloat는 첫 프레임 전에는 먹지 않을 때가 있어 한 번 더 넣는다.
            ApplyVolumes();
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            DOTween.Kill(this);
            if (instance == this)
            {
                instance = null;
            }
        }

        AudioMixerGroup FindGroup(string groupName)
        {
            var groups = mixer.FindMatchingGroups(groupName);
            if (groups == null || groups.Length == 0)
            {
                return null;
            }

            foreach (var g in groups)
            {
                if (g != null && g.name == groupName)
                {
                    return g;
                }
            }

            return groups[0];
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // 퍼즐 씬이 Additive로 열려도 여기서는 아무것도 하지 않으므로 배경음이 이어진다.
            if (!string.IsNullOrEmpty(config.vnSceneName) && scene.name == config.vnSceneName)
            {
                PlayBgmInternal(config.vnOpeningBgm != null ? config.vnOpeningBgm : VnDefaultBgm());
            }
        }

        /// <summary>VNMain 기본 배경음(SoundConfig.vnDefaultBgm, 비었으면 보기 소리)으로 짧게 넘긴다. 같은 곡이면 잇는다.</summary>
        public static void PlayVnDefaultBgm()
        {
            var m = Instance;
            if (m != null)
            {
                m.PlayBgmInternal(m.VnDefaultBgm());
            }
        }

        AudioClip VnDefaultBgm()
        {
            if (config.vnDefaultBgm != null)
            {
                return config.vnDefaultBgm;
            }

            if (!config.generateToneWhenMissing)
            {
                return null;
            }

            if (toneBgm == null)
            {
                toneBgm = ToneClips.CreateBgmLoop();
            }

            return toneBgm;
        }

        AudioClip PreviewSfxClip()
        {
            if (config.previewSfx != null)
            {
                return config.previewSfx;
            }

            if (!config.generateToneWhenMissing)
            {
                return null;
            }

            if (toneSfx == null)
            {
                toneSfx = ToneClips.CreateBeep();
            }

            return toneSfx;
        }

        // ---------- 배경음 ----------

        /// <summary>배경음을 튼다. 지금 도는 곡과 같으면 잇고, 다르면 짧게 넘긴다.</summary>
        public static void PlayBgm(AudioClip clip)
        {
            var m = Instance;
            if (m != null)
            {
                m.PlayBgmInternal(clip);
            }
        }

        /// <summary>배경음을 짧게 줄여 멈춘다.</summary>
        public static void StopBgm()
        {
            var m = Instance;
            if (m != null)
            {
                int i = m.currentBgm;
                m.FadeBgm(i, 0f, () => m.bgmSources[i].Stop());
            }
        }

        /// <summary>배경음 크기에 곱하는 배율(0~1, 기본 1). 설정의 볼륨과 따로 둔다. 저장하지 않는다.</summary>
        public static float BgmDuck
        {
            get
            {
                var m = Instance;
                return m != null ? m.bgmDuck : 1f;
            }
            set
            {
                var m = Instance;
                if (m != null)
                {
                    m.bgmDuck = Mathf.Clamp01(value);
                    m.ApplyVolumes();
                }
            }
        }

        /// <summary>지금 도는 배경음 곡. 없으면 null.</summary>
        public static AudioClip CurrentBgm
        {
            get
            {
                var m = Instance;
                if (m == null)
                {
                    return null;
                }

                var src = m.bgmSources[m.currentBgm];
                return src.isPlaying ? src.clip : null;
            }
        }

        void PlayBgmInternal(AudioClip clip)
        {
            if (clip == null)
            {
                return;
            }

            var current = bgmSources[currentBgm];
            if (current.clip == clip && current.isPlaying)
            {
                FadeBgm(currentBgm, 1f, null);
                return;
            }

            int next = 1 - currentBgm;
            var src = bgmSources[next];
            if (src.clip != clip || !src.isPlaying)
            {
                src.clip = clip;
                src.time = 0f;
                bgmFade[next] = 0f;
                ApplyVolumes();
                src.Play();
            }

            int old = currentBgm;
            currentBgm = next;
            FadeBgm(next, 1f, null);
            FadeBgm(old, 0f, () => bgmSources[old].Stop());
        }

        void FadeBgm(int index, float target, TweenCallback onDone)
        {
            var running = bgmTweens[index];
            if (running != null && running.IsActive())
            {
                running.Kill();
            }

            bgmTweens[index] = null;
            float seconds = config.bgmCrossfadeSeconds;
            if (seconds <= 0f)
            {
                bgmFade[index] = target;
                ApplyVolumes();
                onDone?.Invoke();
                return;
            }

            var tween = DOTween.To(() => bgmFade[index], v =>
                {
                    bgmFade[index] = v;
                    ApplyVolumes();
                }, target, seconds)
                .SetUpdate(true)
                .SetEase(Ease.Linear)
                .SetTarget(this);
            if (onDone != null)
            {
                tween.OnComplete(onDone);
            }

            bgmTweens[index] = tween;
        }

        // ---------- 효과음 ----------

        /// <summary>효과음을 SFX 갈래로 한 번 낸다.</summary>
        public static void PlaySfx(AudioClip clip)
        {
            var m = Instance;
            if (m != null && clip != null)
            {
                m.sfxSource.PlayOneShot(clip);
            }
        }

        /// <summary>효과음 갈래에서 지금 소리가 나고 있으면 참.</summary>
        public static bool SfxPlaying
        {
            get
            {
                var m = instance;
                return m != null && m.sfxSource != null && m.sfxSource.isPlaying;
            }
        }

        /// <summary>효과음 갈래에서 나고 있는 소리를 끊는다. 대사의 자동 넘김 줄(전화 연결음)이 넘어갈 때 쓴다.</summary>
        public static void StopSfx()
        {
            var m = instance;
            if (m != null && m.sfxSource != null)
            {
                m.sfxSource.Stop();
            }
        }

        /// <summary>효과음을 SFX 갈래로 크기 volumeScale(0~1)을 곱해 한 번 낸다.</summary>
        public static void PlaySfx(AudioClip clip, float volumeScale)
        {
            var m = Instance;
            if (m != null && clip != null)
            {
                m.sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
            }
        }

        /// <summary>값 에셋의 메뉴 단추 소리(uiClickSfx)를 낸다. 비었으면 조용하다.</summary>
        public static void PlayUiClick()
        {
            if (Config != null) PlaySfx(Config.uiClickSfx);
        }

        /// <summary>값 에셋의 보기 효과음(없으면 삑 소리)을 낸다.</summary>
        public static void PlayPreviewSfx()
        {
            var m = Instance;
            if (m != null)
            {
                PlaySfx(m.PreviewSfxClip());
            }
        }

        // ---------- 볼륨 ----------

        public static float GetVolume(SoundChannel channel)
        {
            var m = Instance;
            if (m == null)
            {
                return 0f;
            }

            switch (channel)
            {
                case SoundChannel.Bgm: return m.bgmVolume;
                case SoundChannel.Sfx: return m.sfxVolume;
                default: return m.masterVolume;
            }
        }

        /// <summary>볼륨(0~1)을 넣는다. 저장하지 않는다(저장되는 설정은 GameSettings).</summary>
        public static void SetVolume(SoundChannel channel, float volume)
        {
            var m = Instance;
            if (m == null)
            {
                return;
            }

            volume = Mathf.Clamp01(volume);
            switch (channel)
            {
                case SoundChannel.Bgm: m.bgmVolume = volume; break;
                case SoundChannel.Sfx: m.sfxVolume = volume; break;
                default: m.masterVolume = volume; break;
            }

            // 예전 저장 키에는 쓰지 않는다.
            m.ApplyVolumes();
        }

        public static void SaveVolumes()
        {
            PlayerPrefs.Save();
        }

        /// <summary>0~1을 dB로: 0은 minDb, 1은 0 dB.</summary>
        public static float ToDecibel(float volume, float minDb)
        {
            if (volume <= 0.0001f)
            {
                return minDb;
            }

            return Mathf.Max(minDb, 20f * Mathf.Log10(volume));
        }

        void ApplyVolumes()
        {
            if (mixer != null)
            {
                mixer.SetFloat(MasterParam, ToDecibel(masterVolume, config.minDb));
                mixer.SetFloat(BgmParam, ToDecibel(bgmVolume, config.minDb));
                mixer.SetFloat(SfxParam, ToDecibel(sfxVolume, config.minDb));
                for (int i = 0; i < bgmSources.Length; i++)
                {
                    if (bgmSources[i] != null)
                    {
                        bgmSources[i].volume = bgmFade[i] * bgmDuck;
                    }
                }

                if (sfxSource != null)
                {
                    sfxSource.volume = 1f;
                }

                return;
            }

            for (int i = 0; i < bgmSources.Length; i++)
            {
                if (bgmSources[i] != null)
                {
                    bgmSources[i].volume = bgmFade[i] * bgmDuck * bgmVolume * masterVolume;
                }
            }

            if (sfxSource != null)
            {
                sfxSource.volume = sfxVolume * masterVolume;
            }
        }
    }
}
