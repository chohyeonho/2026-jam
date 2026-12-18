using UnityEngine;

namespace BeforeJam.Core
{
    /// <summary>
    /// 진짜 곡이 들어오기 전 보기 소리: AudioClip.Create로 만든 사인파.
    /// </summary>
    public static class ToneClips
    {
        const int Rate = 44100;

        /// <summary>C E G E D F A F를 0.5초씩 도는 4초짜리 고리.</summary>
        public static AudioClip CreateBgmLoop()
        {
            float[] notes = { 261.63f, 329.63f, 392.00f, 329.63f, 293.66f, 349.23f, 440.00f, 349.23f };
            const float noteSeconds = 0.5f;
            int perNote = (int)(Rate * noteSeconds);
            var data = new float[perNote * notes.Length];
            for (int n = 0; n < notes.Length; n++)
            {
                float f = notes[n];
                for (int s = 0; s < perNote; s++)
                {
                    float t = s / (float)Rate;
                    float attack = Mathf.Clamp01(t / 0.03f);
                    float release = Mathf.Clamp01((noteSeconds - t) / 0.12f);
                    float env = attack * release;
                    float v = Mathf.Sin(2f * Mathf.PI * f * t) * 0.16f
                            + Mathf.Sin(2f * Mathf.PI * f * 0.5f * t) * 0.08f;
                    data[n * perNote + s] = v * env;
                }
            }
            var clip = AudioClip.Create("ToneBgmLoop", data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>짧게 줄어드는 삑 소리.</summary>
        public static AudioClip CreateBeep(float frequency = 880f, float seconds = 0.12f)
        {
            int length = Mathf.Max(1, (int)(Rate * seconds));
            var data = new float[length];
            for (int s = 0; s < length; s++)
            {
                float t = s / (float)Rate;
                float env = Mathf.Clamp01(t / 0.005f) * Mathf.Exp(-t * 30f);
                data[s] = Mathf.Sin(2f * Mathf.PI * frequency * t) * 0.35f * env;
            }
            var clip = AudioClip.Create("ToneBeep", length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
