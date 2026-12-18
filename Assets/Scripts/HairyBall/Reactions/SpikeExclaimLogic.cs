// 느낌표 하나를 '다음에 빗을 구역' 위에 띄우는 셈. 씬도 카메라도 만지지 않는 순수 함수다.
// 다음에 빗을 구역은 목표 판정(HairyBallGoal.TryGetNextRegion)이 준다: 아직 빗지 않은 구역 가운데 꼬리 자리에서 가장 먼 구역이다. 먼 곳부터 가까운 곳으로 이끈다.
// Step이 느낌표가 가리키는 구역을 정한다(새 구역이 HoldSeconds 이어진 뒤에 옮긴다). Current가 옮기는 동안의 방향을, MarkSpot이 그 방향의 월드 자리를 낸다:
// 카메라에서 보이는 쪽이면 그 방향의 공 겉 조금 밖, 공 뒤쪽이면 그 방향에 가장 가까운 공 테두리 위 조금 밖이다. 그리기는 SpikeExclaim이 한다.
// 느낌표 그림의 아래 가운데가 놓일 화면 자리(MarkFoot)와 화면 배율(MarkScale)도 여기서 센다:
// 보이는 면이면 가리키는 털의 화면 자리에 그림의 아래 끝이 오고, 뒤쪽이면 공의 화면 테두리에서 한 값만큼 밖에 그림이 뜬다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    /// <summary>느낌표 하나의 상태. 느낌표는 이것 하나뿐이다.</summary>
    public struct ExclaimGuide
    {
        public bool active;        // 떠 있는지
        public Vector3 target;     // 가리키는 구역의 가운데 방향(공 로컬 단위 벡터)
        public Vector3 from;       // 옮기기 시작한 방향(공 로컬 단위 벡터)
        public float movedAt;      // 옮기기 시작한 때
        public float bornAt;       // 처음 나타난 때(튀어 오르는 것은 이때 한 번)
        public bool waiting;       // 새 다음 구역을 지켜보는 중인지
        public Vector3 next;       // 지켜보는 새 구역의 가운데 방향
        public float nextSince;    // 그 구역이 다음 구역이 된 때
    }

    public static class SpikeExclaimLogic
    {
        /// <summary>새 다음 구역이 이만큼(초) 이어진 뒤에 느낌표를 옮긴다. 빗는 동안 다음 구역이 자주 바뀌어도 느낌표가 정신없이 뛰지 않게 한다.</summary>
        public const float HoldSeconds = 0.3f;
        /// <summary>느낌표가 새 구역으로 미끄러져 가는 시간(초).</summary>
        public const float SlideSeconds = 0.15f;
        /// <summary>이 각도(도) 안의 두 방향은 같은 구역으로 본다.</summary>
        public const float SameDegrees = 0.5f;

        /// <summary>느낌표의 상태를 이번 프레임의 다음 구역에 맞춘다. hasNext가 false면(다음 구역이 없거나 정리가 끝났으면) 바로 꺼진다.
        /// 꺼져 있다가 다음 구역이 생기면 바로 그 위에 나타난다(bornAt = now). 떠 있는 동안 다음 구역이 바뀌면, 새 구역이 HoldSeconds 이어진 뒤에 SlideSeconds 동안 미끄러져 옮긴다.
        /// 그 전에 다음 구역이 원래 구역으로 돌아오거나 또 다른 구역으로 바뀌면 기다림은 처음부터다.</summary>
        public static void Step(ref ExclaimGuide guide, bool hasNext, Vector3 next, float now)
        {
            if (!hasNext || next.sqrMagnitude < 1e-12f)
            {
                guide.active = false;
                guide.waiting = false;
                return;
            }
            next = next.normalized;
            if (!guide.active)
            {
                guide.active = true;
                guide.target = next;
                guide.from = next;
                guide.movedAt = now - SlideSeconds;
                guide.bornAt = now;
                guide.waiting = false;
                return;
            }
            if (Vector3.Angle(guide.target, next) <= SameDegrees)
            {
                guide.waiting = false;
                return;
            }
            if (!guide.waiting || Vector3.Angle(guide.next, next) > SameDegrees)
            {
                guide.waiting = true;
                guide.next = next;
                guide.nextSince = now;
            }
            if (now - guide.nextSince < HoldSeconds) return;
            guide.from = Current(guide, now);
            guide.target = next;
            guide.movedAt = now;
            guide.waiting = false;
        }

        /// <summary>지금 느낌표가 가리키는 방향(공 로컬 단위 벡터). 옮기는 SlideSeconds 동안은 전 방향에서 새 방향으로 공 겉을 따라 부드럽게 간다. 꺼져 있으면 0 벡터.</summary>
        public static Vector3 Current(ExclaimGuide guide, float now)
        {
            if (!guide.active) return Vector3.zero;
            float t = SlideSeconds > 0f ? Mathf.Clamp01((now - guide.movedAt) / SlideSeconds) : 1f;
            if (t >= 1f) return guide.target;
            t = t * t * (3f - 2f * t);
            Vector3 at = Vector3.Slerp(guide.from, guide.target, t);
            return at.sqrMagnitude < 1e-12f ? guide.target : at.normalized;
        }

        /// <summary>떠 있는 느낌표의 수. 0 아니면 1이다.</summary>
        public static int ActiveCount(ExclaimGuide guide) => guide.active ? 1 : 0;

        /// <summary>공의 테두리(카메라에서 보이는 반구의 끝)가 카메라 쪽 방향과 이루는 각의 코사인. 공 반지름 / 카메라까지의 거리다. 카메라가 멀수록 0에 가깝다.</summary>
        public static float RimCos(Vector3 center, float radius, Vector3 cameraPosition)
        {
            float far = (cameraPosition - center).magnitude;
            return far <= 1e-6f ? 1f : Mathf.Clamp01(Mathf.Max(0f, radius) / far);
        }

        /// <summary>월드 방향 direction의 공 겉 점이 카메라에서 보이는 쪽인지.</summary>
        public static bool IsFront(Vector3 direction, Vector3 center, float radius, Vector3 cameraPosition)
        {
            Vector3 toCamera = cameraPosition - center;
            if (direction.sqrMagnitude < 1e-12f || toCamera.sqrMagnitude < 1e-12f) return false;
            return Vector3.Dot(direction.normalized, toCamera.normalized) >= RimCos(center, radius, cameraPosition);
        }

        /// <summary>느낌표가 설 공 겉 점의 바깥 방향(월드 단위 벡터). 구역 방향 direction이 카메라에서 보이는 쪽이면 그 방향 그대로다.
        /// 뒤쪽이면 화면에서 그 방향에 가장 가까운 테두리 점이다: v를 카메라 쪽 단위 벡터, h를 RimCos, p를 direction에서 v 몫을 뺀 것의 단위 벡터라 할 때 h*v + sqrt(1-h*h)*p.
        /// direction이 딱 테두리에 있으면 두 식이 같은 점을 내니 앞과 뒤의 경계에서 자리가 이어진다. direction이 카메라 정반대라 p가 없으면 fallbackUp(카메라의 위) 쪽 테두리다.</summary>
        public static Vector3 SpotNormal(Vector3 direction, Vector3 center, float radius, Vector3 cameraPosition, Vector3 fallbackUp)
        {
            if (direction.sqrMagnitude < 1e-12f) return Vector3.zero;
            Vector3 d = direction.normalized;
            Vector3 toCamera = cameraPosition - center;
            if (toCamera.sqrMagnitude < 1e-12f) return d;
            Vector3 v = toCamera.normalized;
            float h = RimCos(center, radius, cameraPosition);
            float along = Vector3.Dot(d, v);
            if (along >= h) return d;
            Vector3 p = d - v * along;
            if (p.sqrMagnitude < 1e-8f) p = fallbackUp - v * Vector3.Dot(fallbackUp, v);
            if (p.sqrMagnitude < 1e-8f) p = Vector3.Cross(v, Mathf.Abs(v.x) < 0.9f ? Vector3.right : Vector3.up);
            p.Normalize();
            return v * h + p * Mathf.Sqrt(Mathf.Max(0f, 1f - h * h));
        }

        /// <summary>느낌표가 가리키는 월드 자리: 공 가운데 center + SpotNormal * 반지름 * (1 + lift). lift는 공 겉에서 조금 띄우는 몫이다.</summary>
        public static Vector3 MarkSpot(Vector3 direction, Vector3 center, float radius, Vector3 cameraPosition, Vector3 fallbackUp, float lift = 0f)
        {
            return center + SpotNormal(direction, center, radius, cameraPosition, fallbackUp) * (Mathf.Max(0f, radius) * (1f + lift));
        }

        /// <summary>느낌표 가운데를 가리키는 자리에서 공 밖 쪽으로 내보내는 거리 가운데 공 화면 지름에 비례하는 몫. 여기에 느낌표 높이의 절반을 더한다.</summary>
        public const float OutPerBall = 0.06f;
        /// <summary>가리키는 자리가 공 가운데에서 공 화면 지름의 이 비율 안이면 밖 쪽이 정해지지 않은 것으로 보고 위쪽으로 내보낸다.</summary>
        public const float CenterPerBall = 0.05f;

        /// <summary>이제 SpikeExclaim은 쓰지 않는다(자리는 MarkFoot이 낸다). 느낌표 가운데의 화면 자리. 가리키는 자리의 화면 자리 spot에서, 공 가운데의 화면 자리 center에서 spot으로 가는 방향(공 밖 쪽)으로 공 화면 지름의 OutPerBall + 느낌표 화면 높이의 절반만큼 나간 곳이다. spot이 center에 붙어 있으면 위쪽으로 나간다.</summary>
        public static Vector2 MarkCenter(Vector2 spot, Vector2 center, float ballDiameter, float markHeight)
        {
            ballDiameter = Mathf.Max(0f, ballDiameter);
            Vector2 out2 = spot - center;
            float far = out2.magnitude;
            Vector2 dir = far <= Mathf.Max(1f, ballDiameter * CenterPerBall) ? Vector2.up : out2 / far;
            return spot + dir * (ballDiameter * OutPerBall + Mathf.Max(0f, markHeight) * 0.5f);
        }

        /// <summary>공의 테두리 밖 거리의 처음 값: 테두리에서 느낌표 그림 가운데까지의 거리를 그림 높이에 대한 비율로 둔다(값 에셋의 exclaimRimGap).</summary>
        public const float RimGapPerHeight = 0.5f;

        /// <summary>카메라에서 본 공의 테두리(윤곽)가 공 가운데 깊이에서 가지는 반지름. 원근 카메라에서는 공이 가까울수록 윤곽이 반지름보다 조금 넓게 보인다: r / sqrt(1 - (r/d)^2). 카메라가 아주 멀면(직교) r 그대로다.</summary>
        public static float SilhouetteRadius(float radius, float cameraDistance)
        {
            radius = Mathf.Max(0f, radius);
            if (float.IsInfinity(cameraDistance) || cameraDistance <= 0f) return radius;
            float ratio = radius / cameraDistance;
            if (ratio >= 0.999f) return radius;
            return radius / Mathf.Sqrt(1f - ratio * ratio);
        }

        /// <summary>느낌표 그림의 아래 가운데(점이 있는 아래 끝)가 놓일 화면 자리.
        /// 보이는 면(front)이면 가리키는 털의 화면 자리 spot 그대로다: 그림이 그 자리 바로 위에 선다.
        /// 뒤쪽이면 공 가운데의 화면 자리 center에서 spot(그쪽 테두리 점의 화면 자리) 방향으로, 공의 화면 테두리 반지름 rimRadius(털 길이까지 든 것)에 그림 높이 markHeight x gapPerHeight를 더한 곳에 그림의 가운데가 온다.
        /// 그래서 테두리에서 그림 가운데까지의 거리가 공이 크든 작든 한 값(markHeight x gapPerHeight)이다. 돌려주는 값은 그 가운데에서 그림 높이의 절반을 내린 아래 가운데다. spot이 center에 붙어 있으면 위쪽 테두리다.</summary>
        public static Vector2 MarkFoot(bool front, Vector2 spot, Vector2 center, float rimRadius, float markHeight, float gapPerHeight)
        {
            if (front) return spot;
            markHeight = Mathf.Max(0f, markHeight);
            Vector2 out2 = spot - center;
            float far = out2.magnitude;
            Vector2 dir = far <= 1f ? Vector2.up : out2 / far;
            Vector2 middle = center + dir * (Mathf.Max(0f, rimRadius) + Mathf.Max(0f, gapPerHeight) * markHeight);
            return new Vector2(middle.x, middle.y - markHeight * 0.5f);
        }

        /// <summary>위 띠의 높이: 화면 맨 위의 꼬리 % 글과 시간 막대가 차지하는 높이(기준 높이 1080 픽셀에서의 픽셀). 끌어들인 느낌표는 이 띠에 들어가지 않는다.</summary>
        public const float TopBandAt1080 = 96f;
        /// <summary>아래 띠의 높이: 화면 맨 아래의 조작 안내 글이 차지하는 높이(기준 높이 1080 픽셀에서의 픽셀). 끌어들인 느낌표는 이 띠에 들어가지 않는다.</summary>
        public const float BottomBandAt1080 = 72f;
        /// <summary>띠의 높이를 재는 기준 화면 높이.</summary>
        public const float BandReferenceHeight = 1080f;

        /// <summary>기준 높이 1080에서의 띠 높이 at1080을 지금 화면 높이 screenHeight의 픽셀로 바꾼다.</summary>
        public static float BandPixels(float at1080, float screenHeight)
        {
            return Mathf.Max(0f, at1080) * Mathf.Max(0f, screenHeight) / BandReferenceHeight;
        }

        /// <summary>뒤쪽일 때 테두리 밖 자리가 화면 밖이면 그림 전체가 화면 안에 들어오게 끌어들인 자리를 낸다. 화면 안에 다 들어와 있으면 foot 그대로다.
        /// foot은 그림의 아래 가운데, size는 그림의 너비와 높이, screen은 화면의 너비와 높이(모두 픽셀)다. 그림이 있을 수 있는 곳은 가로 0..너비, 세로 bottomBand..높이-topBand다(위 띠와 아래 띠는 피한다).
        /// 공 가운데의 화면 자리 center에서 그림 가운데로 가는 방향을 지킨 채, 그림이 그 안에 다 들어올 때까지 center 쪽으로 당긴다. 공에 겹쳐도 된다.
        /// center가 그 안에 없어 방향을 지킬 수 없으면 가장 가까운 안쪽 자리로 옮긴다.</summary>
        public static Vector2 PullIntoScreen(Vector2 foot, Vector2 size, Vector2 screen, float topBand, float bottomBand, Vector2 center)
        {
            float w = Mathf.Max(0f, size.x), h = Mathf.Max(0f, size.y);
            float minX = w * 0.5f, maxX = screen.x - w * 0.5f;
            float minY = Mathf.Max(0f, bottomBand) + h * 0.5f, maxY = screen.y - Mathf.Max(0f, topBand) - h * 0.5f;
            if (maxX < minX || maxY < minY) return foot; // 그림이 들어갈 자리가 없다
            Vector2 middle = new Vector2(foot.x, foot.y + h * 0.5f);
            if (middle.x >= minX && middle.x <= maxX && middle.y >= minY && middle.y <= maxY) return foot;
            Vector2 d = middle - center;
            float t = 1f;
            if (middle.x > maxX) t = Mathf.Min(t, (maxX - center.x) / d.x);
            if (middle.x < minX) t = Mathf.Min(t, (minX - center.x) / d.x);
            if (middle.y > maxY) t = Mathf.Min(t, (maxY - center.y) / d.y);
            if (middle.y < minY) t = Mathf.Min(t, (minY - center.y) / d.y);
            Vector2 pulled = center + d * Mathf.Max(0f, t);
            pulled.x = Mathf.Clamp(pulled.x, minX, maxX);
            pulled.y = Mathf.Clamp(pulled.y, minY, maxY);
            return new Vector2(pulled.x, pulled.y - h * 0.5f);
        }

        /// <summary>느낌표 한 칸이 화면 몇 픽셀인지. 화면의 픽셀 격자(가로 gridWidth칸)를 알면 그 한 칸(screenWidth / gridWidth, 반올림)에 맞추고, 모르면(0 이하) 빗 배율 combScale의 절반(올림)으로 한다. 1보다 작아지지 않는다.</summary>
        public static int MarkScale(int combScale, float screenWidth, float gridWidth)
        {
            if (gridWidth > 0f && screenWidth > 0f) return Mathf.Max(1, Mathf.RoundToInt(screenWidth / gridWidth));
            return Mathf.Max(1, (combScale + 1) / 2);
        }
    }
}
