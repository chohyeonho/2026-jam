// 카메라는 target(공) 정면에 고정하고, 오른쪽 단추를 누른 채 끌면 공을 돌린다. 휠로 거리를 바꾼다.
// 돌리기는 자유 굴리기다: 끌 때마다 화면의 세로축과 가로축 둘레의 작은 돌림을 공의 돌림에 덧곱한다(BallTurnLogic.Drag). 끄는 쪽으로 보이는 면이 따라오고, 좌우도 위아래도 각도 제한이 없다.
// 공 오브젝트에 장, 털, 영점 표시, 꼬리 목표, 콜라이더가 함께 붙어 있어 공을 돌리면 모두 같이 돈다.
// 붓과 판정은 장 transform의 로컬 좌표로 하므로 돌려도 깨지지 않는다. 그래서 뒤쪽 지점도 앞으로 가져올 수 있다.
// Cinemachine 대신 이 스크립트 하나로 한다. 거리와 속도는 인스펙터에서 바꾼다.
using UnityEngine;
using UnityEngine.InputSystem;

namespace BeforeJam.HairyBall
{
    public class OrbitCamera : MonoBehaviour
    {
        [SerializeField] Transform target;
        [Tooltip("1920x1080에서 공 지름이 화면 높이의 약 60%가 되는 거리. 둘레에 여백이 넉넉하게 남는다.")]
        [SerializeField] float distance = 4.55f;
        [SerializeField] float minDistance = 2f;
        [SerializeField] float maxDistance = 8f;
        [Tooltip("끌기 한 픽셀에 공이 도는 각(도)")]
        [SerializeField] float rotateSpeed = 0.25f;
        [Tooltip("휠 한 단위에 바뀌는 거리. Windows 휠 한 칸은 보통 120단위다.")]
        [SerializeField] float zoomSpeed = 0.004f;
        [Tooltip("고정 시점의 좌우 각(도). 0이면 정면이다.")]
        [SerializeField] float yaw;
        [Tooltip("고정 시점의 내려다보는 각(도). 바닥의 그림자가 납작한 타원으로 보일 만큼만 둔다.")]
        [SerializeField] float pitch = 8f;

        HairyBallGoal goal;
        int goalLookFrame = -1000;

        /// <summary>고양이 커지기의 지금 배율(1이 처음 크기). 카메라가 휠 거리를 이 값으로 나눈 거리에 선다.</summary>
        public float GrowScale { get; private set; } = 1f;

        public Transform Target
        {
            get => target;
            set => target = value;
        }

        /// <summary>고정 시점(카메라)의 돌림. 끌기의 두 축(화면 세로축, 가로축)이 여기서 나온다.</summary>
        public Quaternion View => Quaternion.Euler(pitch, yaw, 0f);

        /// <summary>화면 픽셀 pixels(오른쪽과 위가 +)만큼 끈 것처럼 공을 굴린다. 오른쪽 끌기가 이 함수를 부르고, 봇과 시험도 이것으로 돌린다. 각도 제한이 없다.</summary>
        public void Turn(Vector2 pixels)
        {
            if (target == null) return;
            target.rotation = BallTurnLogic.Drag(target.rotation, pixels, rotateSpeed, View);
        }

        /// <summary>공을 돌림 rotation으로 바로 놓는다.</summary>
        public void SetTurn(Quaternion rotation)
        {
            if (target == null) return;
            target.rotation = rotation;
        }

        /// <summary>공을 좌우 yawDegrees, 위아래 pitchDegrees로 적은 돌림으로 바로 놓는다(BallTurnLogic.Rotation). 자르는 각이 없다.</summary>
        public void SetTurn(float yawDegrees, float pitchDegrees) => SetTurn(BallTurnLogic.Rotation(yawDegrees, pitchDegrees));

        void LateUpdate()
        {
            Mouse mouse = Mouse.current;
            Quaternion view = View;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed && target != null)
                {
                    // 오른쪽으로 끌면 보이는 면이 오른쪽으로, 위로 끌면 위로 간다. 공이 어떻게 돌아가 있든 같고, 막는 각이 없다.
                    Vector2 delta = mouse.delta.ReadValue();
                    if (delta.sqrMagnitude > 0f) Turn(delta);
                }
                float scroll = mouse.scroll.ReadValue().y;
                distance -= scroll * zoomSpeed;
            }
            distance = Mathf.Clamp(distance, minDistance, maxDistance);

            // 고양이 커지기: 휠로 정한 거리를 진행률의 배율로 나눠 다가간다(CatGrowLogic). 휠 줌은 그 위에 그대로 곱해진다. 값 에셋에서 꺼져 있으면 1배다.
            if (goal == null && target != null && Time.frameCount - goalLookFrame >= 30)
            {
                goalLookFrame = Time.frameCount;
                goal = target.GetComponentInChildren<HairyBallGoal>();
            }
            GrowScale = CatGrowLogic.Of(goal);

            Vector3 center = target != null ? target.position : Vector3.zero;
            transform.SetPositionAndRotation(center - view * Vector3.forward * CatGrowLogic.Distance(distance, GrowScale), view);
        }
    }
}
