using UnityEngine;

namespace BeforeJam.HairyBall
{
    /// <summary>
    /// 정리 끝부터 꼬리가 뽑힐 때까지의 소리 값. Resources/HairyBall/TailSoundSettings 에셋이 있으면 그것을 읽고, 없으면 기본값을 쓴다(소리가 비어 조용하다).
    /// </summary>
    [CreateAssetMenu(fileName = "TailSoundSettings", menuName = "BeforeJam/Tail Sound Settings")]
    public sealed class TailSoundSettings : ScriptableObject
    {
        /// <summary>Resources 아래 에셋 자리.</summary>
        public const string ResourcePath = "HairyBall/TailSoundSettings";

        [Header("정리 끝")]
        [Tooltip("정리가 끝난 순간(꼬리 100%) 한 번 내는 소리")]
        [SerializeField] AudioClip clearClip;
        [SerializeField, Range(0f, 1f)] float clearVolume = 1f;
        [Tooltip("켜면 정리가 끝난 순간 배경음을 짧게 줄여 멈춘다. VN으로 돌아가면 PuzzleCommand가 기본 배경음을 다시 튼다")]
        [SerializeField] bool stopBgmOnClear = true;

        [Header("꼬리가 다 자람")]
        [Tooltip("꼬리가 다 자란 순간(HairyBallGoal.TailPopped) 한 번 내는 소리")]
        [SerializeField] AudioClip popClip;
        [SerializeField, Range(0f, 1f)] float popVolume = 1f;

        [Header("꼬리 당기기")]
        [Tooltip("꼬리를 잡고 당기는 동안 내는 소리. 잡을 때 처음부터 틀고, 당긴 양이 늘지 않으면 줄여 멈췄다가 다시 당기면 잇는다. 놓으면 멈춘다")]
        [SerializeField] AudioClip stretchClip;
        [SerializeField, Range(0f, 1f)] float stretchVolume = 1f;
        [Tooltip("당긴 양 0일 때의 음높이 배율")]
        [SerializeField, Range(0.5f, 2f)] float stretchPitchFrom = 0.9f;
        [Tooltip("당긴 양 1일 때의 음높이 배율")]
        [SerializeField, Range(0.5f, 2f)] float stretchPitchTo = 1.4f;
        [Tooltip("당긴 양이 이 시간(초)보다 오래 늘지 않으면 줄여 멈춘다")]
        [SerializeField, Min(0f)] float stretchStillGrace = 0.1f;
        [Tooltip("줄여 멈추는 데 걸리는 시간(초)")]
        [SerializeField, Min(0f)] float stretchFadeOut = 0.08f;

        [Header("꼬리가 뽑힘")]
        [Tooltip("꼬리가 다 뽑힌 순간(TailPullLayer.PulledOut) 한 번 내는 소리")]
        [SerializeField] AudioClip pullOutClip;
        [SerializeField, Range(0f, 1f)] float pullOutVolume = 0.71f;

        public AudioClip ClearClip => clearClip;
        public float ClearVolume => clearVolume;
        public bool StopBgmOnClear => stopBgmOnClear;
        public AudioClip PopClip => popClip;
        public float PopVolume => popVolume;
        public AudioClip StretchClip => stretchClip;
        public float StretchVolume => stretchVolume;
        public float StretchPitchFrom => stretchPitchFrom;
        public float StretchPitchTo => stretchPitchTo;
        public float StretchStillGrace => stretchStillGrace;
        public float StretchFadeOut => stretchFadeOut;
        public AudioClip PullOutClip => pullOutClip;
        public float PullOutVolume => pullOutVolume;

        static TailSoundSettings current;

        /// <summary>Resources의 에셋, 없으면 기본값을 든 새 인스턴스.</summary>
        public static TailSoundSettings Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<TailSoundSettings>(ResourcePath);
                    if (current == null)
                    {
                        current = CreateInstance<TailSoundSettings>();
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
