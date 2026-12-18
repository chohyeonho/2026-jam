using UnityEngine;

namespace BeforeJam.VN
{
    /// <summary>
    /// 대본의 &lt;&lt;move 장소&gt;&gt;에서 나는 소리. 문 소리를 내고 doorLead초 뒤부터 발소리 목록을 차례로 돌려 가며
    /// stepCount번, stepInterval초마다 낸다. 화면은 문 소리와 함께 어두워지고, 마지막 발 뒤 stepInterval초가 지나면 밝아진다.
    /// </summary>
    [CreateAssetMenu(fileName = "VnMoveSettings", menuName = "BeforeJam/VN Move Settings")]
    public sealed class VnMoveSettings : ScriptableObject
    {
        [Tooltip("옮기기 시작할 때 낼 문 소리. 비워 두면 문 소리 없이 발소리부터 낸다")]
        [SerializeField] AudioClip door;
        [Tooltip("문 소리를 낸 뒤 첫 발까지(초)")]
        [Min(0f)]
        [SerializeField] float doorLead = 0.9f;
        [Tooltip("차례로 돌려 가며 낼 발소리")]
        [SerializeField] AudioClip[] footsteps = new AudioClip[0];
        [Tooltip("한 번 옮길 때 내는 발 수. 0이면 발소리를 내지 않는다")]
        [Min(0)]
        [SerializeField] int stepCount = 4;
        [Tooltip("발 사이 간격(초)")]
        [Min(0f)]
        [SerializeField] float stepInterval = 0.3f;

        public AudioClip Door => door;
        public float DoorLead => doorLead;
        public AudioClip[] Footsteps => footsteps;
        public int StepCount => stepCount;
        public float StepInterval => stepInterval;
    }
}
