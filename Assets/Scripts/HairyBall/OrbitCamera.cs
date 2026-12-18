// 카메라는 target(공) 정면에 고정하고, 오른쪽 단추를 누른 채 끌면 공을 돌린다. 휠로 거리를 바꾼다.
// 돌리기는 좌우 돌기(공의 세로축 둘레)와 끝이 막힌 끄덕임(화면의 가로축 둘레) 두 값뿐이고, 공의 돌림은 그 두 값에서 매번 새로 만든다(BallTurnLogic). 그래서 얼굴이 옆으로 눕지 않는다.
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

        [Tooltip("위아래로 끌어 공을 끄덕이게 할 수 있는 끝(도). 너무 느슨 85(위아래가 뒤집힐 듯 넘어간다), 너무 빡빡 20(위와 아래쪽 털을 못 본다), 중간 60.")]
        [SerializeField] float maxNodDegrees = BallTurnLogic.DefaultMaxPitch;

        // 공의 돌림은 이 두 값에서 매번 새로 만든다(BallTurnLogic.Rotation). 끌기를 섞어도 옆으로 눕는 기울음이 쌓이지 않는다.
        float ballYaw;
        float ballPitch;
        bool turnKnown;
        Quaternion written;

        public Transform Target
        {
            get => target;
            set
            {
                target = value;
                turnKnown = false;
            }
        }

        /// <summary>공의 좌우 돌기(도, 세계 세로축 둘레). 0이 처음 모습이고 180이면 꼬리 쪽이 앞이다.</summary>
        public float BallYaw => ballYaw;
        /// <summary>공의 끄덕임(도). 위아래 maxNodDegrees에서 멈춘다.</summary>
        public float BallPitch => ballPitch;

        /// <summary>화면 픽셀 pixels(오른쪽과 위가 +)만큼 끈 것처럼 공을 돌린다. 오른쪽 끌기가 이 함수를 부르고, 봇과 시험도 이것으로 돌린다.</summary>
        public void Turn(Vector2 pixels)
        {
            if (target == null) return;
            SyncTurn();
            BallTurnLogic.Drag(ref ballYaw, ref ballPitch, pixels, rotateSpeed, maxNodDegrees);
            Apply();
        }

        /// <summary>공을 좌우 돌기 yawDegrees, 끄덕임 pitchDegrees로 바로 놓는다. 끄덕임은 한도 안으로 잘린다.</summary>
        public void SetTurn(float yawDegrees, float pitchDegrees)
        {
            if (target == null) return;
            ballYaw = BallTurnLogic.Wrap(yawDegrees);
            ballPitch = BallTurnLogic.ClampPitch(pitchDegrees, maxNodDegrees);
            turnKnown = true;
            Apply();
        }

        // 처음이거나 다른 코드가 공의 돌림을 직접 바꿨으면, 지금 돌림에서 두 값을 다시 읽어 거기서 이어 돌린다.
        void SyncTurn()
        {
            if (turnKnown && target.rotation == written) return;
            BallTurnLogic.FromRotation(target.rotation, maxNodDegrees, out ballYaw, out ballPitch);
            turnKnown = true;
        }

        void Apply()
        {
            target.rotation = BallTurnLogic.Rotation(ballYaw, ballPitch);
            written = target.rotation;
        }

        void LateUpdate()
        {
            Mouse mouse = Mouse.current;
            Quaternion view = Quaternion.Euler(pitch, yaw, 0f);
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed && target != null)
                {
                    // 오른쪽으로 끌면 앞면이 오른쪽으로, 위로 끌면 앞면이 위로 간다. 좌우는 세로축 둘레로만 돌고 위아래는 끝이 막힌 끄덕임이라 얼굴이 옆으로 눕지 않는다.
                    Vector2 delta = mouse.delta.ReadValue();
                    if (delta.sqrMagnitude > 0f) Turn(delta);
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
