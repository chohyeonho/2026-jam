// 오른쪽 단추를 누른 채 끌면 카메라가 target 둘레를 돌고, 휠로 거리를 바꾼다.
// Cinemachine 대신 이 스크립트 하나로 한다. 거리와 속도는 인스펙터에서 바꾼다.
using UnityEngine;
using UnityEngine.InputSystem;

namespace BeforeJam.HairyBall
{
    public class OrbitCamera : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] float distance = 4f;
        [SerializeField] float minDistance = 2f;
        [SerializeField] float maxDistance = 8f;
        [Tooltip("끌기 한 픽셀에 도는 각(도)")]
        [SerializeField] float rotateSpeed = 0.25f;
        [Tooltip("휠 한 단위에 바뀌는 거리. Windows 휠 한 칸은 보통 120단위다.")]
        [SerializeField] float zoomSpeed = 0.004f;
        [SerializeField] float yaw;
        [SerializeField] float pitch = 20f;
        [SerializeField] float minPitch = -80f;
        [SerializeField] float maxPitch = 80f;

        public Transform Target
        {
            get => target;
            set => target = value;
        }

        void LateUpdate()
        {
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed)
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    yaw += delta.x * rotateSpeed;
                    pitch -= delta.y * rotateSpeed;
                }
                float scroll = mouse.scroll.ReadValue().y;
                distance -= scroll * zoomSpeed;
            }
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            distance = Mathf.Clamp(distance, minDistance, maxDistance);

            Vector3 center = target != null ? target.position : Vector3.zero;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(center - rotation * Vector3.forward * distance, rotation);
        }
    }
}
