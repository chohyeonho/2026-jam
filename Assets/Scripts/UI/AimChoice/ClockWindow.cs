using UnityEngine;

namespace UI.AimChoice
{
    /// <summary>
    /// 시계 창. WindowCommands의 event로 제 이름(clock)이 오면 켜지고, 과녁 모듈의 제한 시간 동안
    /// 바늘을 한 바퀴 돌린다. 제한 시간이 아닐 때 바늘은 6시가 아닌 자리(restAngle)에 멈춰 있다.
    /// </summary>
    public sealed class ClockWindow : MonoBehaviour
    {
        [Tooltip("창 명령을 알리는 처리기.")]
        [SerializeField] WindowCommands windows;

        [Tooltip("제한 시간을 알리는 과녁 모듈.")]
        [SerializeField] AimChoicePresenter aim;

        [Tooltip("이 창의 이름. <<show_window clock>> 의 clock.")]
        [SerializeField] string windowName = "clock";

        [Tooltip("켜고 끌 창의 뿌리. 이 컴포넌트가 붙은 오브젝트가 아닌 자식으로 둔다.")]
        [SerializeField] GameObject root;

        [Tooltip("돌릴 바늘. 피벗을 시계 가운데에 둔다.")]
        [SerializeField] RectTransform hand;

        [Tooltip("멈춰 있을 때 바늘의 각도(도). 0이 12시, 시계 방향이 음수다. 6시(-180)가 아닌 자리에 둔다.")]
        [SerializeField] float restAngle = -100f;

        bool spinning;

        /// <summary>창이 보이는가. 봇이 B 전에는 false, B 뒤에는 true인지 본다.</summary>
        public bool IsShown => root != null && root.activeSelf;
        /// <summary>바늘이 제한 시간에 맞춰 도는 중인가.</summary>
        public bool IsSpinning => spinning;
        /// <summary>바늘의 지금 각도(도).</summary>
        public float HandAngle { get; private set; }

        void Awake()
        {
            HandAngle = restAngle;
            ApplyHand();
            if (root != null)
            {
                root.SetActive(false);
            }

            if (windows != null)
            {
                windows.WindowShown += OnShown;
                windows.WindowHidden += OnHidden;
            }

            if (aim != null)
            {
                aim.TimeLimitStarted += OnLimitStarted;
                aim.TimeLimitEnded += OnLimitStopped;
                aim.AimEnded += OnLimitStopped;
            }
        }

        void OnDestroy()
        {
            if (windows != null)
            {
                windows.WindowShown -= OnShown;
                windows.WindowHidden -= OnHidden;
            }

            if (aim != null)
            {
                aim.TimeLimitStarted -= OnLimitStarted;
                aim.TimeLimitEnded -= OnLimitStopped;
                aim.AimEnded -= OnLimitStopped;
            }
        }

        void Update()
        {
            if (!spinning || aim == null)
            {
                return;
            }

            HandAngle = restAngle - 360f * aim.TimeLimitProgress;
            ApplyHand();
        }

        void OnShown(string name)
        {
            if (name == windowName && root != null)
            {
                root.SetActive(true);
            }
        }

        void OnHidden(string name)
        {
            if (name != windowName)
            {
                return;
            }

            spinning = false;
            HandAngle = restAngle;
            ApplyHand();
            if (root != null)
            {
                root.SetActive(false);
            }
        }

        void OnLimitStarted(float seconds)
        {
            spinning = IsShown;
        }

        void OnLimitStopped()
        {
            spinning = false;
        }

        void ApplyHand()
        {
            if (hand != null)
            {
                hand.localEulerAngles = new Vector3(0f, 0f, HandAngle);
            }
        }
    }
}
