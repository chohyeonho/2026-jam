// 카메라는 target(공) 정면에 고정하고, 오른쪽 단추를 누른 채 끌면 공을 돌린다. 휠로 거리를 바꾼다.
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

        public Transform Target
        {
            get => target;
            set => target = value;
        }

        /// <summary>켜면 오른쪽 끌기와 휠 입력을 받지 않는다. 정리가 끝나 공이 스스로 돌 때(ClearTurn) 켠다.</summary>
        public bool InputBlocked { get; set; }

        void LateUpdate()
        {
            Mouse mouse = InputBlocked ? null : Mouse.current;
            Quaternion view = Quaternion.Euler(pitch, yaw, 0f);
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed && target != null)
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    // 오른쪽으로 끌면 앞면이 오른쪽으로, 위로 끌면 앞면이 위로 간다.
                    Quaternion spin = Quaternion.AngleAxis(-delta.x * rotateSpeed, view * Vector3.up)
                        * Quaternion.AngleAxis(delta.y * rotateSpeed, view * Vector3.right);
                    target.rotation = spin * target.rotation;
                }
                float scroll = mouse.scroll.ReadValue().y;
                distance -= scroll * zoomSpeed;
            }
            distance = Mathf.Clamp(distance, minDistance, maxDistance);

            Vector3 center = target != null ? target.position : Vector3.zero;
            transform.SetPositionAndRotation(center - view * Vector3.forward * distance, view);
        }
    }
}
