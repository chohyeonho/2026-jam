using UnityEngine;

namespace BeforeJam.VN
{
    /// <summary>
    /// 암전 전환(VisualNovelStage.Blackout)의 값. 배경, 장면, 초상이 바뀌는 화면 전환은 모두 이 길이로 덮고 걷는다.
    /// Resources/BlackoutSettings 에셋이 있으면 그것을 읽고, 없으면 이 클래스의 기본값을 쓴다.
    /// </summary>
    [CreateAssetMenu(fileName = "BlackoutSettings", menuName = "BeforeJam/Blackout Settings")]
    public sealed class BlackoutSettings : ScriptableObject
    {
        /// <summary>Resources 아래 에셋 이름.</summary>
        public const string ResourcePath = "BlackoutSettings";

        [Tooltip("화면을 검게 덮는 데 걸리는 시간(초, 시간 배율과 상관없다)")]
        [SerializeField, Min(0f)] float coverDuration = 0.15f;
        [Tooltip("다 바꾼 뒤 검은 덮개를 걷는 데 걸리는 시간(초, 시간 배율과 상관없다)")]
        [SerializeField, Min(0f)] float revealDuration = 0.2f;
        [Tooltip("차원문 일렁임(<<portalwarp>>) 앞에 화면을 덮는 시간(초). 0이면 덮지 않고 바로 일렁인다. 배경과 초상은 어느 쪽이든 가장 흐린 때에 바뀐다")]
        [SerializeField, Min(0f)] float portalCoverDuration = 0f;

        public float CoverDuration => coverDuration;
        public float RevealDuration => revealDuration;
        public float PortalCoverDuration => portalCoverDuration;

        static BlackoutSettings current;

        /// <summary>Resources의 에셋, 없으면 기본값을 든 새 인스턴스.</summary>
        public static BlackoutSettings Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<BlackoutSettings>(ResourcePath);
                    if (current == null)
                    {
                        current = CreateInstance<BlackoutSettings>();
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
