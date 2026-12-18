using UnityEngine;

namespace BeforeJam.HairyBall.Comb
{
    /// <summary>
    /// 빗질 소리의 값. Resources/HairyBall/CombSoundSettings 에셋이 있으면 그것을 읽고, 없으면 기본값을 쓴다(소리가 비어 조용하다).
    /// </summary>
    [CreateAssetMenu(fileName = "CombSoundSettings", menuName = "BeforeJam/Comb Sound Settings")]
    public sealed class CombSoundSettings : ScriptableObject
    {
        /// <summary>Resources 아래 에셋 자리.</summary>
        public const string ResourcePath = "HairyBall/CombSoundSettings";

        [Tooltip("빗는 동안 되풀이해 트는 소리. 비우면 소리를 내지 않는다")]
        [SerializeField] AudioClip clip;
        [Tooltip("빗는 동안의 크기(0~1). 효과음 볼륨과 전체 볼륨을 곱해 낸다")]
        [SerializeField, Range(0f, 1f)] float volume = 0.6f;
        [Tooltip("소리가 켜질 때 커지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0f)] float fadeIn = 0.05f;
        [Tooltip("소리가 꺼질 때 줄어드는 데 걸리는 시간(초)")]
        [SerializeField, Min(0f)] float fadeOut = 0.15f;
        [Tooltip("빗는 중에 마우스가 이 시간(초)보다 오래 멈춰 있으면 소리를 끈다")]
        [SerializeField, Min(0f)] float stillGrace = 0.1f;
        [Tooltip("한 프레임에 마우스가 이만큼(1920x1080 기준 화면 픽셀) 넘게 움직여야 움직인 것으로 친다. 화면 높이에 비례한다")]
        [SerializeField, Min(0f)] float movePixels = 0.5f;

        public AudioClip Clip => clip;
        public float Volume => volume;
        public float FadeIn => fadeIn;
        public float FadeOut => fadeOut;
        public float StillGrace => stillGrace;
        public float MovePixels => movePixels;

        static CombSoundSettings current;

        /// <summary>Resources의 에셋, 없으면 기본값을 든 새 인스턴스.</summary>
        public static CombSoundSettings Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<CombSoundSettings>(ResourcePath);
                    if (current == null)
                    {
                        current = CreateInstance<CombSoundSettings>();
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
