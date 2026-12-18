// 공을 빗는 동안(왼쪽 끌기로 포인터가 공 위에 있고 마우스가 움직이는 동안) 빗질 소리를 되풀이해 튼다.
// 멈추거나 손을 떼면 짧게 줄여 끄고, 다시 빗으면 끊긴 자리부터 잇는다. 시간 배율이 0이면(일시 정지) 바로 멈춘다.
// 크기는 SoundManager의 효과음 갈래를 따른다: 믹서가 있으면 그 SFX 그룹으로 보내고, 없으면 전체와 효과음 볼륨을 곱한다.
using BeforeJam.Core;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;

namespace BeforeJam.HairyBall.Comb
{
    public sealed class CombSound : MonoBehaviour
    {
        const float ReferenceHeight = 1080f;

        HairyBallBrush brush;
        CombSoundSettings settings;
        AudioSource source;
        float fade;
        float stillFor;

        public void Init(HairyBallBrush brush)
        {
            this.brush = brush;
            settings = CombSoundSettings.Current;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.clip = settings.Clip;
            source.outputAudioMixerGroup = SfxGroup();
            source.volume = 0f;
            fade = 0f;
            stillFor = 0f;
        }

        void Update()
        {
            if (source == null || source.clip == null) return;
            if (Time.timeScale <= 0f)
            {
                fade = 0f;
                if (source.isPlaying) source.Pause();
                return;
            }

            bool wants = brush != null && brush.isActiveAndEnabled && brush.IsCombing && Moving();
            float duration = wants ? settings.FadeIn : settings.FadeOut;
            float step = duration <= 0f ? 1f : Time.unscaledDeltaTime / duration;
            fade = Mathf.MoveTowards(fade, wants ? 1f : 0f, step);

            if (fade > 0f && !source.isPlaying) source.UnPause();
            if (fade > 0f && !source.isPlaying) source.Play();
            source.volume = fade * settings.Volume * ChannelVolume();
            if (fade <= 0f && source.isPlaying) source.Pause();
        }

        // 빗는 중에 마우스가 움직였는지. 멈춘 뒤 stillGrace초까지는 움직이는 것으로 본다.
        bool Moving()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return false;
            float threshold = settings.MovePixels * Screen.height / ReferenceHeight;
            if (mouse.delta.ReadValue().magnitude > threshold)
            {
                stillFor = 0f;
                return true;
            }

            stillFor += Time.unscaledDeltaTime;
            return stillFor <= settings.StillGrace;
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
