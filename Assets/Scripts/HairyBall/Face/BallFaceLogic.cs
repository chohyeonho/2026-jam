// 털난 공 앞면의 픽셀 얼굴(눈 둘, 입, 볼 둘)의 자리 셈. 씬도 카메라도 만지지 않는 순수 함수다.
// 공의 중심과 돌림과 반지름, 꼬리 방향, 카메라 자리를 받아 부분마다 자리와 보이는지를 돌려준다. 그리기는 BallFaceLayer가 한다.
// 얼굴은 공에 붙어 있다: 부분마다 공 로컬의 방향이 상수이고, 공을 돌리면 같이 돈다. 처음에는 카메라 쪽(로컬 -z)을 본다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public enum BallFacePart
    {
        LeftEye = 0,
        RightEye = 1,
        Mouth = 2,
        LeftCheek = 3,
        RightCheek = 4,
    }

    public struct BallFaceSpot
    {
        public BallFacePart part;
        public Vector3 local;  // 공 로컬 단위 구 위 방향(꼬리를 피해 올린 뒤)
        public Vector3 world;  // 사각형 중심(털 끝보다 살짝 바깥)
        public bool visible;   // 법선이 카메라 쪽에서 HideDegrees 안에 있는지
    }

    public static class BallFaceLogic
    {
        public const int PartCount = 5;

        // 기준 그림(주황 털공, 털까지의 지름 380px쯤)에서 잰 값: 눈 중심은 공 중심에서 좌우 0.29, 아래 0.04(털까지의 반지름 기준),
        // 입은 아래 0.18, 볼은 좌우 0.37에 아래 0.15. 카메라(거리 3.86)에서 털 겉 윤곽은 tan 0.303(=1.12/3.69)이고,
        // 띄운 얼굴(반지름 1.14, 앞면)의 로컬 가로 x는 tan 0.419x(=1.14x/2.72)로 보이니 로컬 값 = 그림 값 x 0.303/0.419 = 그림 값 x 0.72다.
        /// <summary>눈 중심의 로컬 가로 벌림(공 반지름 1 기준). 두 눈 사이가 공 지름의 3분의 1쯤이 된다.</summary>
        public const float EyeX = 0.22f;
        /// <summary>눈 중심의 로컬 높이. 가운데에서 조금 아래다.</summary>
        public const float EyeY = -0.03f;
        /// <summary>입의 로컬 높이. 두 눈 사이 가운데에서 조금 아래다.</summary>
        public const float MouthY = -0.13f;
        /// <summary>볼의 로컬 가로 벌림. 눈보다 바깥이다.</summary>
        public const float CheekX = 0.27f;
        /// <summary>볼의 로컬 높이. 눈보다 아래다.</summary>
        public const float CheekY = -0.11f;

        /// <summary>사각형 중심을 공 겉에서 띄우는 높이(공 반지름 1 기준). 누운 털 끝이 hairLength 0.12라 그보다 살짝 바깥이다.</summary>
        public const float Lift = 0.14f;
        /// <summary>부분의 법선이 카메라 쪽에서 이 각도(도)를 넘게 벌어지면 보이지 않는다.</summary>
        public const float HideDegrees = 80f;
        /// <summary>그림 한 칸의 월드 길이 / 공 반지름. 가로 144칸 격자에서 공 지름이 52칸쯤이라 공 중심 깊이의 한 칸은 2/52 = 0.0385이고,
        /// 띄운 앞면은 카메라에 가까워(2.72/3.86) 한 칸이 0.027쯤이다. 그림 한 칸이 화면 한 칸으로 읽힌다.</summary>
        public const float TexelPerRadius = 0.027f;

        // 지금은 꼬리 자리가 얼굴의 정반대(TailDirection)라 아래 올림은 늘 0이다. 꼬리를 얼굴 가까이에 따로 주는 경우에만 쓰인다.
        // 꼬리와 겹치는지(옛 값의 셈): tailDirection이 (0, -0.196, -0.981)로 로컬 -z에서 아래로 11.3도다. 올리지 않은 입은 (0, -0.13, -0.99)로 아래 7.5도라
        // 둘 사이가 3.8도뿐이다. 꼬리 표시(지름 0.12, 각반지름 3.3도쯤)와 입이 맞닿으니 겹친다. 그래서 얼굴을 통째로 위로 돌려 TailClearDegrees만큼 띄운다:
        // 12 - 3.8 = 8.2도를 올리면 입은 위 0.7도, 눈은 위 6.5도쯤에 온다.
        /// <summary>얼굴의 어느 부분도 꼬리에서 이 각도(도) 안에 두지 않는다.</summary>
        public const float TailClearDegrees = 12f;
        /// <summary>꼬리를 피해 얼굴을 올리는 각도의 위 끝(도).</summary>
        public const float MaxRaiseDegrees = 15f;

        /// <summary>얼굴 그림(한 장에 눈, 입, 볼을 나란히 둔다)의 가로 세로 칸 수.</summary>
        public const int AtlasWidth = 13;
        public const int AtlasHeight = 5;

        /// <summary>올리기 전의 부분 방향(공 로컬 단위 구 위). 왼쪽은 화면 왼쪽(로컬 -x)이다.</summary>
        public static Vector3 BaseLocal(BallFacePart part)
        {
            float x, y;
            switch (part)
            {
                case BallFacePart.LeftEye: x = -EyeX; y = EyeY; break;
                case BallFacePart.RightEye: x = EyeX; y = EyeY; break;
                case BallFacePart.Mouth: x = 0f; y = MouthY; break;
                case BallFacePart.LeftCheek: x = -CheekX; y = CheekY; break;
                default: x = CheekX; y = CheekY; break;
            }
            return new Vector3(x, y, -Mathf.Sqrt(Mathf.Max(0f, 1f - x * x - y * y)));
        }

        /// <summary>꼬리(공 로컬 방향)를 피해 얼굴을 위로 돌릴 각도(도). 꼬리가 얼굴에서 TailClearDegrees 넘게 떨어져 있거나 입보다 위에 있으면 0이다.</summary>
        public static float RaiseDegrees(Vector3 tailLocal)
        {
            if (tailLocal.sqrMagnitude < 1e-8f) return 0f;
            tailLocal.Normalize();
            if (tailLocal.y > MouthY) return 0f; // 꼬리가 입보다 위면 올려도 멀어지지 않는다
            float nearest = 180f;
            for (int i = 0; i < PartCount; i++)
                nearest = Mathf.Min(nearest, Vector3.Angle(BaseLocal((BallFacePart)i), tailLocal));
            if (nearest >= TailClearDegrees) return 0f;
            return Mathf.Min(MaxRaiseDegrees, TailClearDegrees - nearest);
        }

        /// <summary>raiseDegrees만큼 위로 돌린 부분 방향(공 로컬). 로컬 x축으로 돌려 -z 쪽이 +y로 올라간다.</summary>
        public static Vector3 Local(BallFacePart part, float raiseDegrees)
        {
            return Quaternion.AngleAxis(raiseDegrees, Vector3.right) * BaseLocal(part);
        }

        /// <summary>얼굴 구역의 각반경에 더하는 여유(도). 부분의 방향은 그림의 가운데라, 그림의 반쪽(눈 4x5칸이 3도쯤)과 화살표 반쪽(5도쯤)의 일부를 이 값이 덮는다.
        /// 너무 느슨 2(얼굴 가장자리에 화살표가 걸친다), 너무 빡빡 15(앞면의 화살표가 거의 다 빠진다), 중간 6.</summary>
        public const float ZoneMarginDegrees = 6f;

        /// <summary>얼굴 구역: raiseDegrees만큼 올린 부분들의 방향을 모두 감싸는 공 로컬의 원뿔. center는 부분 방향들의 평균 방향(단위 벡터),
        /// radiusDegrees는 center에서 가장 먼 부분까지의 각에 ZoneMarginDegrees를 더한 값이다. 화살표 겹이 이 안에는 화살표를 띄우지 않는다.</summary>
        public static void Zone(float raiseDegrees, out Vector3 center, out float radiusDegrees)
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < PartCount; i++) sum += Local((BallFacePart)i, raiseDegrees);
            center = sum.sqrMagnitude > 1e-12f ? sum.normalized : Vector3.back;
            float farthest = 0f;
            for (int i = 0; i < PartCount; i++)
                farthest = Mathf.Max(farthest, Vector3.Angle(center, Local((BallFacePart)i, raiseDegrees)));
            radiusDegrees = farthest + ZoneMarginDegrees;
        }

        /// <summary>얼굴의 가운데 방향(공 로컬 단위 벡터): 올리지 않은 얼굴 다섯 부분 방향의 평균이다. 처음에 카메라가 보는 앞면(로컬 -z) 가운데에서 조금 아래다.
        /// 얼굴 자리는 여기서 먼저 정해지고, 털을 모을 곳(꼬리 자리)은 늘 이 방향의 정반대다(TailDirection).</summary>
        public static Vector3 FaceDirection
        {
            get
            {
                Zone(0f, out Vector3 center, out _);
                return center;
            }
        }

        /// <summary>털을 모을 곳(꼬리 자리, 동그라미)의 방향(공 로컬 단위 벡터): 얼굴 가운데 방향의 정반대다. HairyBallGoal.TailOf가 이 값을 낸다.</summary>
        public static Vector3 TailDirection => -FaceDirection;

        /// <summary>꼬리(공 로컬 방향)를 피해 올린 얼굴의 구역. Place가 놓는 부분들과 같은 올림을 쓴다. 꼬리가 얼굴의 정반대(TailDirection)면 올림은 0이다.</summary>
        public static void Zone(Vector3 tailLocal, out Vector3 center, out float radiusDegrees)
        {
            Zone(RaiseDegrees(tailLocal), out center, out radiusDegrees);
        }

        /// <summary>부분마다 자리와 보이는지를 spots(길이 PartCount)에 채운다.</summary>
        public static void Place(Vector3 center, Quaternion rotation, float radius, Vector3 tailLocal,
            Vector3 cameraPosition, Vector3 cameraForward, bool orthographic, BallFaceSpot[] spots)
        {
            if (spots == null) return;
            float raise = RaiseDegrees(tailLocal);
            for (int i = 0; i < PartCount && i < spots.Length; i++)
            {
                var part = (BallFacePart)i;
                Vector3 local = Local(part, raise);
                Vector3 normal = rotation * local;
                Vector3 world = center + normal * (radius * (1f + Lift));
                spots[i] = new BallFaceSpot
                {
                    part = part,
                    local = local,
                    world = world,
                    visible = Faces(normal, world, cameraPosition, cameraForward, orthographic),
                };
            }
        }

        /// <summary>법선 normal이 카메라 쪽에서 HideDegrees 안에 있는지.</summary>
        public static bool Faces(Vector3 normal, Vector3 point, Vector3 cameraPosition, Vector3 cameraForward, bool orthographic)
        {
            Vector3 toCamera = orthographic ? -cameraForward : cameraPosition - point;
            if (toCamera.sqrMagnitude < 1e-12f) return false;
            return Vector3.Angle(normal, toCamera) <= HideDegrees;
        }

        /// <summary>부분의 그림 자리(칸): x, y는 왼쪽 아래 칸, width, height는 칸 수. 눈 4x5, 입 4x1, 볼 3x2.</summary>
        public static RectInt Cells(BallFacePart part)
        {
            switch (part)
            {
                case BallFacePart.LeftEye:
                case BallFacePart.RightEye: return new RectInt(0, 0, 4, 5);
                case BallFacePart.Mouth: return new RectInt(5, 0, 4, 1);
                default: return new RectInt(10, 0, 3, 2);
            }
        }

        /// <summary>그림의 칸 (x, y)가 무엇인지(y는 아래에서 위로): 0 투명, 1 어두운 색(눈과 입), 2 흰 점, 3 분홍(볼).</summary>
        public static int Texel(int x, int y)
        {
            if (x < 0 || y < 0 || x >= AtlasWidth || y >= AtlasHeight) return 0;
            if (x <= 3) return x == 1 && y == 3 ? 2 : 1; // 눈: 어두운 네모, 왼쪽 위에서 한 칸 들어간 곳에 흰 점
            if (x >= 5 && x <= 8) return y == 0 ? 1 : 0; // 입: 가로줄
            if (x >= 10 && x <= 12) return y <= 1 ? 3 : 0; // 볼: 가로 네모
            return 0;
        }
    }
}
