using UnityEngine;

namespace BeforeJam.Core
{
    /// <summary>
    /// AudioSource 와 같은 오브젝트에 붙어 그 소리의 표본에 설정의 배율(전체 × 그룹)을 곱한다.
    /// AudioSource.volume 은 1 을 넘지 못하므로 200%(배율 2)는 여기서 곱한다. 결과는 -1 에서 1 로 자른다.
    /// 배율이 1(100%)이면 표본을 건드리지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VolumeBoost : MonoBehaviour
    {
        public SoundChannel channel = SoundChannel.Sfx;

        void OnAudioFilterRead(float[] data, int channels)
        {
            Scale(data, GameSettings.GainFor(channel));
        }

        /// <summary>표본에 배율을 곱하고 -1 에서 1 로 자른다.</summary>
        public static void Scale(float[] data, float gain)
        {
            if (data == null || gain == 1f)
            {
                return;
            }

            for (int i = 0; i < data.Length; i++)
            {
                float v = data[i] * gain;
                if (v > 1f)
                {
                    v = 1f;
                }
                else if (v < -1f)
                {
                    v = -1f;
                }

                data[i] = v;
            }
        }
    }
}
