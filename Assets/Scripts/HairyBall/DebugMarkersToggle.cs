// 확인용 점(빨강, 파랑: 털이 뾰족하게 솟는 지점 표지, 초록: 꼬리 목표 표지)을 평소에는 숨기고 에디터에서만 F1로 켜고 끈다.
// 표지는 ZeroFinder와 HairyBallGoal이 장 오브젝트 아래에 만들고, ZeroFinder는 다시 셀 때마다 SetActive를 바꾼다.
// 그래서 이 컴포넌트는 SetActive가 아닌 Renderer.enabled만 맡고, 그들의 LateUpdate 뒤에 매 프레임 맞춘다.
// F2는 쓰지 않는다(예전의 F2 소리 설정 창은 없어졌다. 소리 크기는 설정 창 SettingsPanel 에 있다).
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BeforeJam.HairyBall
{
    [DefaultExecutionOrder(1000)]
    public class DebugMarkersToggle : MonoBehaviour
    {
        public const string ZeroMarkerName = "Zero Marker";
        public const string GoalMarkerName = "Tail Goal Marker";

        [Tooltip("표지를 찾을 부모. 비워 두면 이 오브젝트다(장, SphereField가 붙은 오브젝트).")]
        [SerializeField] Transform root;
        [Tooltip("처음에 보일지. 평소에는 숨긴다.")]
        [SerializeField] bool shown;

        public bool Shown => shown;

        void Awake()
        {
            if (root == null) root = transform;
        }

        // F1은 에디터에서만 듣는다. 빌드한 게임에서는 확인용 점을 켤 길이 없다.
        void Update()
        {
#if UNITY_EDITOR && ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.f1Key.wasPressedThisFrame) shown = !shown;
#endif
        }

        void LateUpdate()
        {
            Apply();
        }

        public void SetShown(bool value)
        {
            shown = value;
            Apply();
        }

        public static bool IsMarker(string objectName)
        {
            return objectName == ZeroMarkerName || objectName == GoalMarkerName;
        }

        void Apply()
        {
            if (root == null) return;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (!IsMarker(child.name)) continue;
                var markerRenderer = child.GetComponent<Renderer>();
                if (markerRenderer != null && markerRenderer.enabled != shown) markerRenderer.enabled = shown;
            }
        }
    }
}
