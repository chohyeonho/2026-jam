using UnityEngine;

namespace BeforeJam.HairyBall
{
    /// <summary>
    /// 남은 시간 경고의 째깍 소리 값. Resources/HairyBall/TimeWarnSoundSettings 에셋이 있으면 그것을 읽고, 없으면 기본값을 쓴다(소리가 비어 조용하다).
    /// </summary>
    [CreateAssetMenu(fileName = "TimeWarnSoundSettings", menuName = "BeforeJam/Time Warn Sound Settings")]
    public sealed class TimeWarnSoundSettings : ScriptableObject
    {
        /// <summary>Resources 아래 에셋 자리.</summary>
        public const string ResourcePath = "HairyBall/TimeWarnSoundSettings";

        [Tooltip("막대가 가장 붉어질 때마다 내는 소리. 째깍과 똑딱을 번갈아 낸다")]
        [SerializeField] AudioClip tickClip;
        [SerializeField] AudioClip tockClip;
        [SerializeField, Range(0f, 1f)] float volume = 0.8f;

        [Tooltip("경고가 시작되면 배경음을 이 배율로 줄인다(0.3이면 약 -10 dB). 째깍 소리가 배경음과 엇박으로 섞이지 않게 한다. 퍼즐 씬이 닫힐 때 1로 돌린다. 1이면 줄이지 않는다")]
        [SerializeField, Range(0f, 1f)] float bgmDuck = 0.3f;
        [Tooltip("배경음을 줄이는 데 걸리는 시간(초)")]
        [SerializeField, Min(0f)] float bgmDuckSeconds = 0.5f;

        public float Volume => volume;
        public float BgmDuck => bgmDuck;
        public float BgmDuckSeconds => bgmDuckSeconds;

        /// <summary>n번째(0부터) 깜빡임에 낼 소리. 짝수는 째깍, 홀수는 똑딱이고, 한쪽이 비면 다른 쪽을 쓴다.</summary>
        public AudioClip ClipFor(int n)
        {
            AudioClip first = n % 2 == 0 ? tickClip : tockClip;
            return first != null ? first : (n % 2 == 0 ? tockClip : tickClip);
        }

        static TimeWarnSoundSettings current;

        /// <summary>Resources의 에셋, 없으면 기본값을 든 새 인스턴스.</summary>
        public static TimeWarnSoundSettings Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<TimeWarnSoundSettings>(ResourcePath);
                    if (current == null)
                    {
                        current = CreateInstance<TimeWarnSoundSettings>();
                        current.hideFlags = HideFlags.DontSave;
                    }
                }

                return current;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            current = null;
        }
    }
}
