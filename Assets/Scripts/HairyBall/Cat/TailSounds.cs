// 정리 끝부터 꼬리가 뽑힐 때까지의 소리를 낸다: 정리 끝(배경음을 멈추고 한 번), 꼬리가 다 자람(한 번), 꼬리 당기기(잡고 당기는 동안), 꼬리가 뽑힘(한 번).
// 값은 TailSoundSettings(Resources)에서 읽는다. 크기는 SoundManager의 효과음 갈래를 따른다.
using BeforeJam.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace BeforeJam.HairyBall
{
    public sealed class TailSounds : MonoBehaviour
    {
        HairyBallGoal goal;
        TailPullLayer pull;
        TailSoundSettings settings;
        AudioSource stretch;
        bool wasGrabbing;
        float lastPulled;
        float stillFor;
        float fade;

        void Start()
        {
            settings = TailSoundSettings.Current;
            goal = GetComponent<HairyBallGoal>();
            if (goal == null) goal = FindAnyObjectByType<HairyBallGoal>();
            pull = GetComponent<TailPullLayer>();
            if (goal != null)
            {
                goal.Cleared += OnCleared;
                goal.TailPopped += OnTailPopped;
            }
            if (pull != null) pull.PulledOut += OnPulledOut;

            stretch = gameObject.AddComponent<AudioSource>();
            stretch.playOnAwake = false;
            stretch.loop = false;
            stretch.spatialBlend = 0f;
            stretch.clip = settings.StretchClip;
            stretch.outputAudioMixerGroup = SfxGroup();
            stretch.volume = 0f;
        }

        void OnDestroy()
        {
            if (goal != null)
            {
                goal.Cleared -= OnCleared;
                goal.TailPopped -= OnTailPopped;
            }
            if (pull != null) pull.PulledOut -= OnPulledOut;
        }

        void OnCleared()
        {
            if (settings.StopBgmOnClear) SoundManager.StopBgm();
            SoundManager.PlaySfx(settings.ClearClip, settings.ClearVolume);
        }

        void OnTailPopped(Vector3 position, Vector3 direction)
        {
            SoundManager.PlaySfx(settings.PopClip, settings.PopVolume);
        }

        void OnPulledOut()
        {
            StopStretch();
            SoundManager.PlaySfx(settings.PullOutClip, settings.PullOutVolume);
        }

        void Update()
        {
            if (stretch == null || stretch.clip == null || pull == null) return;
            if (Time.timeScale <= 0f)
            {
                if (stretch.isPlaying) stretch.Pause();
                return;
            }

            bool grabbing = pull.IsGrabbing && !pull.IsOut;
            float pulled = pull.Pulled;
            if (grabbing && !wasGrabbing)
            {
                // 잡은 순간: 처음부터 튼다.
                stretch.time = 0f;
                stretch.Play();
                stretch.Pause();
                lastPulled = pulled;
                stillFor = settings.StretchStillGrace + 1f;
                fade = 0f;
            }
            wasGrabbing = grabbing;
            if (!grabbing)
            {
                if (stretch.isPlaying || fade > 0f) StopStretch();
                return;
            }

            // 당긴 양이 늘 때만 소리가 난다. 멈추면 stretchStillGrace 뒤에 줄여 멈춘다.
            if (pulled > lastPulled + 0.001f) stillFor = 0f;
            else stillFor += Time.unscaledDeltaTime;
            lastPulled = pulled;

            bool wants = stillFor <= settings.StretchStillGrace;
            float step = wants || settings.StretchFadeOut <= 0f ? 1f : Time.unscaledDeltaTime / settings.StretchFadeOut;
            fade = Mathf.MoveTowards(fade, wants ? 1f : 0f, step);
            stretch.pitch = Mathf.Lerp(settings.StretchPitchFrom, settings.StretchPitchTo, Mathf.Clamp01(pulled));
            stretch.volume = fade * settings.StretchVolume * ChannelVolume();
            if (fade > 0f && !stretch.isPlaying && stretch.time < stretch.clip.length) stretch.UnPause();
            if (fade <= 0f && stretch.isPlaying) stretch.Pause();
        }

        void StopStretch()
        {
            fade = 0f;
            if (stretch != null)
            {
                stretch.Stop();
                stretch.volume = 0f;
            }
        }

        static float ChannelVolume()
        {
            if (SoundManager.UsesMixer) return 1f;
            return SoundManager.GetVolume(SoundChannel.Master) * SoundManager.GetVolume(SoundChannel.Sfx);
        }

        static AudioMixerGroup SfxGroup()
        {
            if (!SoundManager.UsesMixer) return null;
            SoundConfig config = SoundManager.Config;
            AudioMixer mixer = config != null && config.mixer != null ? config.mixer : Resources.Load<AudioMixer>(SoundManager.MixerResourcePath);
            if (mixer == null) return null;
            AudioMixerGroup[] groups = mixer.FindMatchingGroups("SFX");
            return groups != null && groups.Length > 0 ? groups[0] : null;
        }
    }
}
