using UnityEngine;

namespace Core.AimChoice
{
    /// <summary>
    /// 과녁식 선택 모듈의 값. 장면마다 이 에셋을 하나씩 두고 흔들림, 숨, 시간만 바꾼다.
    /// 길이 단위는 캔버스 기준 해상도(1920x1080)의 픽셀이고, 모듈이 캔버스 배율을 곱해 화면 픽셀로 쓴다.
    /// </summary>
    [CreateAssetMenu(fileName = "AimChoiceSettings", menuName = "Before Jam/Aim Choice Settings")]
    public sealed class AimChoiceSettings : ScriptableObject
    {
        [Header("조준")]
        [Tooltip("조준선이 마우스를 따라가는 빠르기. 1초에 움직이는 화면 픽셀이다. 크면 마우스에 바로 붙는다.")]
        [SerializeField, Min(1f)] float aimSpeed = 4000f;

        [Header("흔들림")]
        [Tooltip("손 떨림의 기본 폭. 기준 해상도 픽셀이다. 흔들림 배율 1, 째깍 박자 사이에서 이만큼 흔들린다.")]
        [SerializeField, Min(0f)] float swayBase = 10f;

        [Tooltip("손 떨림의 가장 큰 폭. 배율, 째깍 출렁임, 과호흡을 다 곱해도 이보다 크게 흔들리지 않는다.")]
        [SerializeField, Min(0f)] float swayMax = 90f;

        [Tooltip("손 떨림이 바뀌는 빠르기. 1초에 지나는 노이즈 거리다.")]
        [SerializeField, Min(0f)] float swayFrequency = 0.9f;

        [Header("째깍 박자")]
        [Tooltip("째깍 소리 한 번과 다음 한 번 사이의 초. 0이면 출렁이지 않는다.")]
        [SerializeField, Min(0f)] float tickInterval = 1f;

        [Tooltip("째깍 할 때 흔들림이 커지는 몫. 0.35면 박자 순간에 폭이 1.35배가 되었다가 다음 박자까지 줄어든다.")]
        [SerializeField, Min(0f)] float tickPulse = 0.35f;

        [Header("숨")]
        [Tooltip("가득 찬 숨으로 오른쪽 단추를 누르고 버틸 수 있는 초.")]
        [SerializeField, Min(0.1f)] float breathDuration = 3f;

        [Tooltip("빈 숨이 다시 가득 차는 초. 숨을 참지 않을 때만 찬다.")]
        [SerializeField, Min(0.1f)] float breathRecoverySeconds = 2.5f;

        [Tooltip("숨이 다 닳은 뒤 과호흡이 이어지는 초. 그동안 숨을 참을 수 없다.")]
        [SerializeField, Min(0f)] float hyperventilationDuration = 2f;

        [Tooltip("과호흡 동안 흔들림 폭에 곱하는 배율.")]
        [SerializeField, Min(1f)] float hyperventilationSwayMultiplier = 2.5f;

        [Tooltip("숨을 참는 동안 모듈 안의 시간 배율. 과녁의 움직임과 제한 시간이 이만큼 느려진다. Time.timeScale은 건드리지 않는다.")]
        [SerializeField, Range(0.05f, 1f)] float holdBreathTimeScale = 0.35f;

        [Header("떨어지는 과녁 (선택지 태그 #fall)")]
        [Tooltip("떨어지는 과녁이 1초에 내려오는 기준 해상도 픽셀.")]
        [SerializeField, Min(1f)] float fallSpeed = 220f;

        [Tooltip("판이 하나 지날 때마다 시계(#watch)가 더 빨리 떨어지는 양. 1초에 기준 해상도 픽셀.")]
        [SerializeField, Min(0f)] float fallSpeedPerRound = 70f;

        [Header("선택지 과녁")]
        [Tooltip("선택지 과녁을 다 맞힐 때까지 주는 초. 시계 창의 바늘이 이 시간에 한 바퀴 돈다. 0이면 제한이 없다.")]
        [SerializeField, Min(0f)] float choiceTimeLimit = 8f;

        [Tooltip("선택지 과녁이 제자리에서 오가는 폭. 기준 해상도 픽셀.")]
        [SerializeField, Min(0f)] float choiceDriftRange = 110f;

        [Tooltip("선택지 과녁이 오가는 빠르기. 1초에 지나는 라디안이다.")]
        [SerializeField, Min(0f)] float choiceDriftSpeed = 1.4f;

        public float AimSpeed => aimSpeed;
        public float SwayBase => swayBase;
        public float SwayMax => swayMax;
        public float SwayFrequency => swayFrequency;
        public float TickInterval => tickInterval;
        public float TickPulse => tickPulse;
        public float BreathDuration => breathDuration;
        public float BreathRecoverySeconds => breathRecoverySeconds;
        public float HyperventilationDuration => hyperventilationDuration;
        public float HyperventilationSwayMultiplier => hyperventilationSwayMultiplier;
        public float HoldBreathTimeScale => holdBreathTimeScale;
        public float FallSpeed => fallSpeed;
        public float FallSpeedPerRound => fallSpeedPerRound;
        public float ChoiceTimeLimit => choiceTimeLimit;
        public float ChoiceDriftRange => choiceDriftRange;
        public float ChoiceDriftSpeed => choiceDriftSpeed;
    }
}
