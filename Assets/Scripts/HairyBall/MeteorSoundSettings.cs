using UnityEngine;

namespace BeforeJam.HairyBall
{
    /// <summary>
    /// 별똥별(MeteorTangle) 소리 값. Resources/HairyBall/MeteorSoundSettings 에셋이 있으면 그것을 읽고, 없으면 기본값을 쓴다(소리가 비어 조용하다).
    /// </summary>
    [CreateAssetMenu(fileName = "MeteorSoundSettings", menuName = "BeforeJam/Meteor Sound Settings")]
    public sealed class MeteorSoundSettings : ScriptableObject
    {
        /// <summary>Resources 아래 에셋 자리.</summary>
        public const string ResourcePath = "HairyBall/MeteorSoundSettings";

        [Tooltip("별똥별이 날아오기 시작할 때 내는 소리. 날아오는 동안 이어지다 닿을 때쯤 잦아든다")]
        [SerializeField] AudioClip flyClip;
        [Tooltip("날아오는 소리의 크기. 8초마다 나므로 닿는 소리보다 작게 둔다")]
        [SerializeField, Range(0f, 1f)] float flyVolume = 0.35f;
        [Tooltip("별똥별이 공에 닿아 털이 뭉치는 순간 내는 소리")]
        [SerializeField] AudioClip landClip;
        [SerializeField, Range(0f, 1f)] float landVolume = 0.8f;

        public AudioClip FlyClip => flyClip;
        public float FlyVolume => flyVolume;
        public AudioClip LandClip => landClip;
        public float LandVolume => landVolume;

        static MeteorSoundSettings current;

        /// <summary>Resources의 에셋, 없으면 기본값을 든 새 인스턴스.</summary>
        public static MeteorSoundSettings Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<MeteorSoundSettings>(ResourcePath);
                    if (current == null)
                    {
                        current = CreateInstance<MeteorSoundSettings>();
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
