// 마우스 자리에 얼굴 달린 파란 빗을 띄운다. 빗이 있는 동안만 시스템 커서를 숨기고, 빗이 사라지면(씬을 떠나면) 되돌린다.
// 빗 너비는 화면의 털공 지름의 약 40%이고, 픽셀이 또렷하도록 정수 배로 키운다.
// 빗은 마우스가 움직이는 방향에 맞춰 돈다: 빗살 쪽이 앞서고 얼굴 쪽이 뒤따른다(CombAngle). 처음과 아래로 끌 때 똑바로 선다. 털결 정돈은 HairyBallBrush가 하는 대로 둔다.
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BeforeJam.HairyBall.Comb
{
    public class CombCursor : MonoBehaviour
    {
        const float CombShareOfBall = 0.4f;

        HairyBallBrush brush;
        RectTransform combRect;
        Image combImage;
        CombFace face = CombFace.Normal;
        bool faceSet;
        bool happy;
        bool holding;
        CombFace heldFace;
        float heldUntil;
        bool cursorWasVisible = true;
        float angle;
        Vector2 pending;
        Vector2 heading;
        Vector2 lastAt;
        bool hasLastAt;

        public HairyBallBrush Brush => brush;
        public RectTransform CombRect => combRect;
        public CombFace Face => face;
        /// <summary>빗 그림의 지금 각도(도, 반시계가 +). 규칙은 CombAngle에 있다.</summary>
        public float AngleDegrees => angle;
        /// <summary>빗 픽셀 한 칸이 화면 몇 픽셀인지.</summary>
        public int PixelScale { get; private set; } = 2;
        /// <summary>값이 있으면 마우스 대신 이 화면 자리에 빗을 둔다. 확인과 연출용.</summary>
        public Vector2? PinnedScreenPosition { get; set; }

        public void Init(HairyBallBrush brush, RectTransform canvasRect)
        {
            this.brush = brush;
            var go = new GameObject("Comb", typeof(RectTransform), typeof(Image));
            combRect = (RectTransform)go.transform;
            combRect.SetParent(canvasRect, false);
            combRect.anchorMin = Vector2.zero;
            combRect.anchorMax = Vector2.zero;
            // 빗살 한가운데가 마우스 자리에 오고, 그 자리를 축으로 돈다.
            combRect.pivot = new Vector2(0.5f, 3f / CombArt.CombHeight);
            combImage = go.GetComponent<Image>();
            combImage.raycastTarget = false;
            ApplyFace();
            Place();
        }

        void OnEnable()
        {
            cursorWasVisible = Cursor.visible;
            Cursor.visible = false;
        }

        void OnDisable() => Cursor.visible = cursorWasVisible;

        /// <summary>정리가 끝난 뒤처럼 계속 웃게 하거나 그만 웃게 한다.</summary>
        public void SetHappy(bool on)
        {
            happy = on;
            ApplyFace();
        }

        /// <summary>얼굴을 seconds 동안 held로 둔다.</summary>
        public void HoldFace(CombFace held, float seconds)
        {
            holding = true;
            heldFace = held;
            heldUntil = Time.unscaledTime + seconds;
            ApplyFace();
        }

        void ApplyFace()
        {
            CombFace want = holding ? heldFace : happy ? CombFace.Happy : CombFace.Normal;
            if (faceSet && want == face) return;
            face = want;
            faceSet = true;
            if (combImage != null) combImage.sprite = CombArt.Comb(want);
        }

        void LateUpdate()
        {
            if (holding && Time.unscaledTime >= heldUntil)
            {
                holding = false;
                ApplyFace();
            }
            Place();
        }

        void Place()
        {
            if (combRect == null) return;
            PixelScale = ScaleFor(brush);
            combRect.sizeDelta = new Vector2(CombArt.CombWidth, CombArt.CombHeight) * PixelScale;
            Mouse mouse = Mouse.current;
            Vector2 at;
            if (PinnedScreenPosition.HasValue) at = PinnedScreenPosition.Value;
            else if (mouse != null) at = mouse.position.ReadValue();
            else at = new Vector2(Screen.width, Screen.height) * 0.5f;
            combRect.anchoredPosition = new Vector2(Mathf.Round(at.x), Mathf.Round(at.y));

            float dt = Mathf.Max(Time.unscaledDeltaTime, 1e-4f);
            Vector2 move = hasLastAt ? at - lastAt : Vector2.zero;
            lastAt = at;
            hasLastAt = true;
            // 작은 움직임은 문턱을 넘을 때까지 모은다(프레임이 빨라 한 프레임 움직임이 작아도 방향을 놓치지 않는다). 멈추면 버린다.
            pending = move == Vector2.zero ? Vector2.zero : pending + move;
            if (CombAngle.Moves(pending))
            {
                heading = pending;
                pending = Vector2.zero;
            }
            // 마지막으로 끈 방향 쪽으로 속도 한도 안에서 돈다. 멈춰도 그 방향을 지킨다.
            angle = CombAngle.Next(angle, heading, dt);
            combRect.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        /// <summary>확인용 자리 넣기: 빗을 화면 자리 screen에 두고, move 쪽으로 끄는 중인 각도로 바로 맞춘다. move가 문턱보다 작으면 각도를 0으로 둔다.</summary>
        public void PlaceForCheck(Vector2 screen, Vector2 move)
        {
            PinnedScreenPosition = screen;
            lastAt = screen;
            hasLastAt = true;
            pending = Vector2.zero;
            heading = CombAngle.Moves(move) ? move : Vector2.zero;
            angle = CombAngle.Moves(move) ? CombAngle.Target(move) : 0f;
            Place();
        }

        /// <summary>털공을 비추는 카메라. 털공과 같은 씬의 켜진 카메라를 먼저 고르고, 없으면 Camera.main.</summary>
        public static Camera ViewCamera(HairyBallBrush brush)
        {
            if (brush != null)
                foreach (Camera cam in Camera.allCameras)
                    if (cam != null && cam.gameObject.scene == brush.gameObject.scene) return cam;
            return Camera.main;
        }

        public static Vector3 BallCenter(HairyBallBrush brush)
        {
            var col = brush.GetComponent<SphereCollider>();
            return col != null ? brush.transform.TransformPoint(col.center) : brush.transform.position;
        }

        public static float BallWorldRadius(HairyBallBrush brush)
        {
            Vector3 s = brush.transform.lossyScale;
            float m = Mathf.Max(Mathf.Abs(s.x), Mathf.Max(Mathf.Abs(s.y), Mathf.Abs(s.z)));
            var col = brush.GetComponent<SphereCollider>();
            return col != null ? col.radius * m : m;
        }

        /// <summary>장의 로컬 단위 구 위 자리 local이 공 겉면에서 놓인 월드 자리.</summary>
        public static Vector3 BallWorldPoint(HairyBallBrush brush, Vector3 local)
            => BallCenter(brush) + brush.transform.TransformDirection(local).normalized * BallWorldRadius(brush);

        /// <summary>공 겉면의 월드 자리 world가 카메라 쪽(공 앞쪽)에 있는지.</summary>
        public static bool FacesCamera(HairyBallBrush brush, Vector3 world, Camera cam)
        {
            Vector3 normal = (world - BallCenter(brush)).normalized;
            Vector3 toCam = cam.orthographic ? -cam.transform.forward : cam.transform.position - world;
            return Vector3.Dot(normal, toCam) > 0f;
        }

        public static float BallScreenDiameter(HairyBallBrush brush)
        {
            Camera cam = ViewCamera(brush);
            if (brush == null || cam == null) return -1f;
            Vector3 c = BallCenter(brush);
            Vector3 a = cam.WorldToScreenPoint(c);
            if (a.z <= 0f) return -1f;
            Vector3 b = cam.WorldToScreenPoint(c + cam.transform.right * BallWorldRadius(brush));
            return Mathf.Abs(b.x - a.x) * 2f;
        }

        /// <summary>빗 너비가 털공 지름의 약 40%가 되는 정수 배율. 털공이 안 보이면 320x180 기준 배율.</summary>
        public static int ScaleFor(HairyBallBrush brush)
        {
            float d = BallScreenDiameter(brush);
            if (d <= 0f) return Mathf.Max(2, Mathf.RoundToInt(Screen.height / 180f));
            return Mathf.Max(2, Mathf.RoundToInt(d * CombShareOfBall / CombArt.CombWidth));
        }
    }
}
