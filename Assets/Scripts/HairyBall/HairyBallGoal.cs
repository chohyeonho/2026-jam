// 털난 공의 꼬리 목표. 공 겉을 구역으로 나눠 '구역마다 꼬리 쪽으로 빗었는가'로 날것 진행률(0~1)을 재고, 그 값을 clearAtAchievement(0.9)로 나눈 것이 보이는 진행률이다. 화면에 보이는 숫자(ShownPercent: 보이는 진행률을 백분율로 반올림한 값)가 100이 되면 정리가 끝난다.
// 구역마다의 기준(gatherRegionShare)은 날것 진행률의 셈과 느낌표가 가리킬 구역을 고르는 데에만 쓰고, 정리 끝을 막지 않는다.
// 장이 바뀔 때마다(영점 찾기가 다시 센 뒤) 표본 점(장의 정점)마다 털 방향이 꼬리 자리로 가는 겉면 위 방향과 gatherAngleDegrees 안인지 보고,
// 구역마다 맞는 털의 비율을 낸다. 비율이 gatherRegionShare 이상인 구역이 빗어진 구역이다. 정리 끝은 한 번만 처리하고, 그 뒤 털이 흐트러져도 되돌리지 않는다.
// 화면 글, 꼬리 길이, 끝 판정이 모두 이 달성도 하나를 읽는다. 털이 솟는 지점과 꼬리의 각거리(FarthestDegrees)는 확인용으로만 남긴다.
// 퍼즐로 열렸으면(PuzzleFlow.IsRunning) 꼬리가 다 자란 뒤(TailPopped 뒤, 늦어도 정리 끝에서 1.5초 뒤) PuzzleFlow.Finish(true)를 부르고, 샌드박스로 혼자 열었으면 화면 글만 바뀐다.
// 꼬리 당기기 층(TailPullLayer)이 붙은 씬에서는 정리가 끝나도 닫지 않고(HoldFinish), 플레이어가 꼬리를 끝까지 뽑은 뒤(FinishAfterPull)에 닫는다.
using System;
using System.Collections.Generic;
using BeforeJam.Flow;
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public class HairyBallGoal : MonoBehaviour
    {
        [SerializeField] float markerSize = 0.12f;
        [SerializeField] float markerLift = 1.04f;
        [SerializeField] Color markerColor = new Color(0.2f, 0.9f, 0.35f, 1f);

        SphereField field;
        ZeroFinder finder;
        HairRenderer hair;
        HairyBallSettings settings;
        GameObject marker;

        // 구역 셈의 상태. 구역 나눔은 표본 수, 구역 수, 꼬리 자리, 빼는 둘레가 바뀔 때만 다시 만든다.
        Vector3[] regionCenters;
        int[] regionOf;
        float[] regionShares;
        int[] regionCounts;
        Vector3 regionsTail;
        float regionsPole = -1f;
        float startRaw;

        /// <summary>설정이 없을 때 쓰는 값들. HairyBallSettings의 gather 값들과 같은 뜻이다.</summary>
        public const float DefaultAngleDegrees = 45f;
        public const int DefaultRegionCount = 24;
        public const float DefaultRegionShare = 0.6f;
        public const float DefaultPoleDegrees = 12f;
        public const float DefaultMinLength = 0.1f;
        public const float DefaultTangleTie = 0.1f;
        /// <summary>빗어지지 않은 구역이 하나라도 있을 때 달성도가 넘지 않는 값. 100%와 정리 끝이 같은 때가 되게 한다.</summary>
        public const float AlmostFull = 0.999f;

        /// <summary>진척 0~1, 보이는 진행률이다(달성도와 같은 값): 날것 진행률을 clearAtAchievement로 나눠 자른 값. 털을 꼬리 쪽으로 빗으면 오르고 흩으면 내린다.</summary>
        public float Progress { get; private set; }
        /// <summary>날것 진행률 0~1: 구역마다 꼬리 쪽으로 빗은 정도(RegionAchievement를 처음 장에서 편 값). 정리가 끝난 뒤에는 끝난 때의 값에 멈춘다.</summary>
        public float RawAchievement { get; private set; }
        /// <summary>정리가 끝났는지: 화면에 보이는 숫자가 100이 됐을 때(ShownPercent(보이는 진행률) >= 100). 한 번 true가 되면 그 뒤 털이 흐트러져도 그대로 둔다.</summary>
        public bool IsCleared { get; private set; }
        /// <summary>지금 꼬리에서 가장 먼, 털이 솟는 지점까지의 각거리(도). 없으면 -1. 확인용이고 판정에는 쓰지 않는다.</summary>
        public float FarthestDegrees { get; private set; } = -1f;
        /// <summary>꼬리 방향(장의 로컬 단위 구 위).</summary>
        public Vector3 TailDirection => TailOf(settings);
        /// <summary>이 판의 값 에셋. Init 전에는 null. 꼬리 흔들림 값(BallCatParts)이 여기서 읽는다.</summary>
        public HairyBallSettings Settings => settings;

        /// <summary>판정이 쓰는 꼬리 목표 반경(도). 지수가 0이 아닌 영점이 모두 꼬리에서 이 각도 안이면 정리 끝이다. 값 에셋이 없으면 0.</summary>
        public float GoalRadiusDegrees => settings != null ? settings.goalRadiusDegrees : 0f;

        /// <summary>구역 수. 아직 세지 않았으면 0.</summary>
        public int RegionCount => regionCenters != null ? regionCenters.Length : 0;
        /// <summary>다음에 빗을 구역의 번호: 아직 빗어지지 않은 구역 가운데 가장 헝클어진(맞는 털의 비율이 가장 낮은) 구역. 비율이 비슷한(gatherTangleTie 안) 구역이 여럿이면 그 가운데 꼬리 자리에서 가장 먼 구역. 없으면(모두 빗어졌거나 정리가 끝났으면) -1.</summary>
        // 얼굴 위의 구역도 다른 구역과 똑같이 다룬다: 제일 헝클어진 곳이면 바로 다음 구역이 된다.
        public int NextRegion { get; private set; } = -1;
        /// <summary>구역 값을 다시 센 뒤(장이 바뀐 프레임) 알린다.</summary>
        public event Action RegionsChanged;

        /// <summary>구역 region의 가운데 방향(공의 로컬 좌표, 단위 벡터). 번호가 틀리면 0 벡터.</summary>
        public Vector3 RegionCenter(int region) => InRange(region) ? regionCenters[region] : Vector3.zero;
        /// <summary>구역 region에서 꼬리 쪽을 향한 털의 비율 0~1. 번호가 틀리면 0.</summary>
        public float RegionShare(int region) => InRange(region) ? regionShares[region] : 0f;
        /// <summary>구역 region이 빗어졌는지(맞는 털의 비율이 gatherRegionShare 이상). 정리가 끝났으면 모두 true.</summary>
        public bool IsRegionCombed(int region) => InRange(region) && (IsCleared || IsCombed(regionShares[region], NeedShare()));
        /// <summary>다음에 빗을 구역의 가운데 방향(공의 로컬 좌표)을 준다. 그런 구역이 없으면 false.</summary>
        public bool TryGetNextRegion(out Vector3 direction)
        {
            direction = RegionCenter(NextRegion);
            return InRange(NextRegion);
        }

        Vector3 nextMark;

        /// <summary>느낌표가 뜰 자리(공의 로컬 좌표, 단위 벡터)를 준다: 다음에 빗을 구역에서 아직 꼬리 쪽을 안 향한 털들 가운데 꼬리에서 가장 먼 쪽 끝(MarkSpotOf). 그런 구역이 없으면 false.
        /// 게임의 느낌표(SpikeExclaim)와 봇 시험이 같은 이 자리를 쓴다: 여기서 꼬리 쪽으로 그은 한 획이 그 구역의 뭉친 털 위를 지나간다.</summary>
        public bool TryGetNextMark(out Vector3 direction)
        {
            bool has = InRange(NextRegion) && nextMark.sqrMagnitude > 1e-12f;
            direction = has ? nextMark : Vector3.zero;
            return has;
        }

        /// <summary>느낌표 자리(단위 벡터): 구역 region의 표본 가운데 아직 꼬리 쪽을 안 향한 털(IsTowardTail이 아닌 칸)들 중 꼬리 자리 tail에서 각거리가 가장 먼 털의 자리다.
        /// 안 향한 털이 구역 전체면 구역의 꼬리에서 먼 쪽 끝이고, 빗겨서 먼 쪽이 맞게 되면 남은 털 쪽으로(옆으로도) 옮겨 온다.
        /// 안 향한 털이 하나도 없으면 구역 가운데다.</summary>
        public static Vector3 MarkSpotOf(IReadOnlyList<Vector3> points, IReadOnlyList<Vector3> vectors, int[] regionOf, int region, Vector3 center, Vector3 tail,
            float angleDegrees, float minLength)
        {
            if (center.sqrMagnitude < 1e-12f) return Vector3.zero;
            Vector3 c = center.normalized;
            if (points == null || vectors == null || regionOf == null || tail.sqrMagnitude < 1e-12f) return c;
            Vector3 t = tail.normalized;
            float farthest = -1f;
            int at = -1;
            int n = Mathf.Min(points.Count, Mathf.Min(vectors.Count, regionOf.Length));
            for (int i = 0; i < n; i++)
            {
                if (regionOf[i] != region) continue;
                if (IsTowardTail(points[i], vectors[i], t, angleDegrees, minLength)) continue;
                float angle = Vector3.Angle(points[i], t);
                if (angle <= farthest) continue;
                farthest = angle;
                at = i;
            }
            if (at < 0 || points[at].sqrMagnitude < 1e-12f) return c;
            return points[at].normalized;
        }

        bool InRange(int region) => regionCenters != null && region >= 0 && region < regionCenters.Length;

        /// <summary>진척이 바뀔 때. 0~1.</summary>
        public event Action<float> ProgressChanged;
        /// <summary>정리가 끝났을 때 한 번.</summary>
        public event Action Cleared;
        /// <summary>달성도 0~1(0 아무것도 안 됨, 1 다 됨), 보이는 진행률이다: 날것 진행률(RawAchievement)을 clearAtAchievement(0.9)로 나눠 자른 값. 화면 글(ZeroHud), 꼬리 길이, 왜곡 곡선, 끝 판정이 이 값 하나를 읽는다.</summary>
        public float Achievement => AchievementOf(Progress, IsCleared);
        /// <summary>보이는 꼬리 길이 몫 0~1. 달성도를 부드럽게 따라간다(BallCatLogic.TailFollow). 꼬리 메시(BallCatParts)가 이 값만큼 자란다.</summary>
        public float TailShown { get; private set; }

        /// <summary>꼬리가 다 자란 순간(보이는 길이 몫이 1에 닿았을 때) 한 번. 인자는 꼬리 자리(공 겉)의 월드 좌표와 꼬리가 뻗는 월드 방향(단위 벡터)이다.</summary>
        // 쓰는 법: goal.TailPopped += (position, direction) => { 이펙트를 position에 두고 direction 쪽으로 튼다 };
        // 완성 이펙트는 여기에 붙인다. 끝 조건이 찬 뒤(Cleared) 보이는 길이가 끝까지 따라간 때라 Cleared보다 조금 늦다.
        public event Action<Vector3, Vector3> TailPopped;

        bool tailPopped;

        /// <summary>정리가 끝난 뒤 꼬리가 다 자라기를 기다리는 가장 긴 시간(초). 이 안에 TailPopped가 안 오면 그때 퍼즐을 닫는다.</summary>
        public const float FinishWaitSeconds = 1.5f;

        bool finishPending;
        float finishWaited;
        bool pulledOut;
        float pulledOutWait;

        /// <summary>켜면 정리가 끝나도 퍼즐을 닫지 않고 기다린다. 꼬리 당기기 층(TailPullLayer)이 꼬리가 뽑히기 전까지 켜 둔다. 그 층이 없는 씬에서는 꺼진 채라 예전처럼 닫힌다.</summary>
        public bool HoldFinish { get; set; }
        /// <summary>꼬리가 다 뽑혀 끝내기를 청했는지(FinishAfterPull이 불렸는지). 퍼즐로 열리지 않은 때에도 선다.</summary>
        public bool FinishAsked { get; private set; }

        /// <summary>꼬리가 다 뽑힌 때 부른다. 기다림을 풀고, 퍼즐로 열렸으면 seconds 뒤(뽑힌 효과가 보일 틈) PuzzleFlow.Finish(true)를 부르게 한다.</summary>
        public void FinishAfterPull(float seconds)
        {
            HoldFinish = false;
            FinishAsked = true;
            pulledOut = true;
            pulledOutWait = Mathf.Max(0f, seconds);
            finishWaited = 0f;
            finishPending = IsCleared && PuzzleFlow.IsRunning;
        }

        /// <summary>달성도 셈. 진척을 0~1로 자른 값이고, 정리가 끝났으면 1이다.</summary>
        public static float AchievementOf(float progress, bool cleared) => cleared ? 1f : Mathf.Clamp01(progress);

        /// <summary>설정이 없을 때의 clearAtAchievement.</summary>
        public const float DefaultClearAt = 0.9f;

        /// <summary>보이는 진행률 0~1: 날것 진행률 raw를 clearAt으로 나눠 0~1로 자른 값. raw가 clearAt에 닿으면 1이고 그때 정리가 끝난다.
        /// clearAt이 0.9면 날것 0.45가 0.5, 0.9 이상이 1이다(날것에 10/9를 곱해 1에서 자른 것).</summary>
        public static float VisibleAchievement(float raw, float clearAt)
        {
            float at = Mathf.Clamp(clearAt, 1e-4f, 1f);
            if (raw >= at - 1e-6f) return 1f;
            return Mathf.Clamp01(raw / at);
        }

        /// <summary>화면에 보일 숫자(퍼센트 정수 0~100): 보이는 진행률 visible을 0~1로 자르고 100을 곱해 반올림한 값(Mathf.RoundToInt).
        /// 화면 글(ZeroHud의 '꼬리 N%')과 정리 끝 판정(IsClearAt)이 둘 다 이 값 하나를 쓴다.</summary>
        public static int ShownPercent(float visible) => Mathf.RoundToInt(Mathf.Clamp01(visible) * 100f);

        /// <summary>설정이 없을 때의 progressWeightPower.</summary>
        public const float DefaultWeightPower = 1.75f;

        /// <summary>진행률 가중치: 가중치 앞 값 value(0~1)의 power 제곱. 0은 0, 1은 1이고 늘 오르기만 하며, power가 1보다 크면 낮은 쪽이 납작하고 1 가까이에서 가파른 볼록한 꼴이다.
        /// 빗기 시작하면 값이 빨리 오르고 뒤로 갈수록 느려지는 것을 펴서, 빗은 양에 대해 보이는 진행률이 거의 곧은 선으로 오르게 한다. power가 1이면 그대로다.</summary>
        public static float ProgressWeight(float value, float power) => Mathf.Pow(Mathf.Clamp01(value), Mathf.Max(0.01f, power));

        /// <summary>보이는 진행률 0~1: 가중치 앞 값 visible(VisibleAchievement가 낸 값)에 가중치(ProgressWeight)를 씌운 값.
        /// 가중치 앞 값이 이미 100으로 보일 값(IsClearAt)이면 1이다: 정리가 끝나는 때가 가중치를 씌우기 전과 같다.</summary>
        public static float ShownAchievement(float visible, float power) => IsClearAt(visible) ? 1f : ProgressWeight(visible, power);

        /// <summary>보이는 진행률 visible로 정리가 끝났는지: 화면에 보일 숫자(ShownPercent)가 100이 되는 때다. 구역마다의 기준은 보지 않는다.</summary>
        public static bool IsClearAt(float visible) => ShownPercent(visible) >= 100;

        /// <summary>공 겉에 고르게 놓은 구역 가운데 방향 count개(피보나치 나선, 단위 벡터). 구역은 이 방향들에 가장 가까운 표본끼리 묶은 것이라 넓이가 비슷하다.</summary>
        public static Vector3[] BuildRegionCenters(int count)
        {
            count = Mathf.Max(1, count);
            var centers = new Vector3[count];
            float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < count; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / count;
                float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                centers[i] = new Vector3(Mathf.Cos(golden * i) * r, y, Mathf.Sin(golden * i) * r);
            }
            return centers;
        }

        /// <summary>표본 점 points(단위 구 위)마다 가장 가까운 구역 가운데(centers)의 번호를 준다.
        /// 꼬리 자리 tail과 그 정반대 점에서 poleDegrees(도) 안의 표본은 꼬리로 가는 방향이 뚜렷하지 않아 어느 구역에도 세지 않는다(-1).</summary>
        public static int[] AssignRegions(IReadOnlyList<Vector3> points, IReadOnlyList<Vector3> centers, Vector3 tail, float poleDegrees)
        {
            int n = points != null ? points.Count : 0;
            var regionOf = new int[n];
            bool usable = centers != null && centers.Count > 0 && tail.sqrMagnitude > 1e-12f;
            Vector3 t = usable ? tail.normalized : Vector3.zero;
            float poleCos = Mathf.Cos(Mathf.Clamp(poleDegrees, 0f, 89f) * Mathf.Deg2Rad);
            for (int i = 0; i < n; i++)
            {
                regionOf[i] = -1;
                Vector3 p = points[i];
                if (!usable || p.sqrMagnitude < 1e-12f) continue;
                p.Normalize();
                if (Mathf.Abs(Vector3.Dot(p, t)) >= poleCos) continue;
                float best = float.NegativeInfinity;
                for (int c = 0; c < centers.Count; c++)
                {
                    float dot = Vector3.Dot(p, centers[c]);
                    if (dot <= best) continue;
                    best = dot;
                    regionOf[i] = c;
                }
            }
            return regionOf;
        }

        /// <summary>점 point(단위 구 위)의 털 vector가 '맞는 털'인지: 그 점에서 꼬리 자리 tail로 가는 겉면 위 방향과 angleDegrees(도) 안이면 true.
        /// 털이 누워 있지 않은 점(겉면 위 길이가 minLength 이하, 털이 솟는 곳)은 맞지 않는 것으로 센다.</summary>
        public static bool IsTowardTail(Vector3 point, Vector3 vector, Vector3 tail, float angleDegrees, float minLength)
        {
            if (point.sqrMagnitude < 1e-12f || tail.sqrMagnitude < 1e-12f) return false;
            Vector3 p = point.normalized;
            Vector3 t = tail.normalized;
            Vector3 toTail = t - p * Vector3.Dot(t, p);
            float toTailLength = toTail.magnitude;
            if (toTailLength < 1e-4f) return false;
            Vector3 v = vector - p * Vector3.Dot(vector, p);
            float length = v.magnitude;
            if (length <= Mathf.Max(minLength, 1e-6f)) return false;
            float cos = Vector3.Dot(v, toTail) / (length * toTailLength);
            return cos >= Mathf.Cos(Mathf.Clamp(angleDegrees, 0f, 180f) * Mathf.Deg2Rad) - 1e-5f;
        }

        /// <summary>구역마다 맞는 털의 비율을 shares에 채운다(counts는 구역마다 센 표본 수). 표본이 하나도 없는 구역은 1(빗어진 것)로 둔다.</summary>
        public static void CountRegionShares(IReadOnlyList<Vector3> points, IReadOnlyList<Vector3> vectors, int[] regionOf, Vector3 tail,
            float angleDegrees, float minLength, float[] shares, int[] counts)
        {
            if (shares == null || counts == null) return;
            int regions = Mathf.Min(shares.Length, counts.Length);
            for (int r = 0; r < regions; r++)
            {
                shares[r] = 0f;
                counts[r] = 0;
            }
            if (points != null && vectors != null && regionOf != null)
            {
                int n = Mathf.Min(points.Count, Mathf.Min(vectors.Count, regionOf.Length));
                for (int i = 0; i < n; i++)
                {
                    int r = regionOf[i];
                    if (r < 0 || r >= regions) continue;
                    counts[r]++;
                    if (IsTowardTail(points[i], vectors[i], tail, angleDegrees, minLength)) shares[r] += 1f;
                }
            }
            for (int r = 0; r < regions; r++) shares[r] = counts[r] > 0 ? shares[r] / counts[r] : 1f;
        }

        /// <summary>구역이 빗어졌는지: 맞는 털의 비율 share가 기준 regionShare 이상.</summary>
        public static bool IsCombed(float share, float regionShare) => share >= regionShare - 1e-6f;

        /// <summary>구역 비율들로 낸 달성도 0~1: 구역마다 비율을 기준 regionShare에서 자른 값의 평균을 regionShare로 나눈 값.
        /// 모든 구역이 기준을 넘으면 정확히 1이고, 하나라도 못 넘으면 AlmostFull을 넘지 않는다.</summary>
        public static float RegionAchievement(IReadOnlyList<float> shares, float regionShare)
        {
            if (shares == null || shares.Count == 0) return 0f;
            float need = Mathf.Clamp(regionShare, 1e-4f, 1f);
            float sum = 0f;
            bool all = true;
            for (int r = 0; r < shares.Count; r++)
            {
                if (IsCombed(shares[r], need)) sum += need;
                else
                {
                    all = false;
                    sum += Mathf.Clamp(shares[r], 0f, need);
                }
            }
            if (all) return 1f;
            return Mathf.Min(sum / (shares.Count * need), AlmostFull);
        }

        /// <summary>처음 장의 값 start를 0%로 삼아 눈금을 편다: raw가 start면 0, 1이면 1. 흩어진 털도 넷에 하나쯤은 맞는 쪽을 보아 처음 값이 0이 아니기 때문이다.
        /// raw가 1(모든 구역이 빗어짐)일 때만 1이 된다.</summary>
        public static float FromStart(float raw, float start)
        {
            if (raw >= 1f) return 1f;
            if (start <= 0f || start >= AlmostFull) return Mathf.Clamp(raw, 0f, AlmostFull);
            return Mathf.Clamp((raw - start) / (1f - start), 0f, AlmostFull);
        }

        /// <summary>다음에 빗을 구역. 비슷하다고 보는 폭은 DefaultTangleTie다.</summary>
        public static int NextRegionOf(IReadOnlyList<float> shares, IReadOnlyList<Vector3> centers, Vector3 tail, float regionShare) =>
            NextRegionOf(shares, centers, tail, regionShare, DefaultTangleTie);

        /// <summary>다음에 빗을 구역: 아직 빗어지지 않은 구역 가운데 가장 헝클어진(맞는 털의 비율 share가 가장 낮은) 구역의 번호. 없으면 -1.
        /// 비율이 가장 낮은 값에서 tangleTie 안인 구역이 여럿이면 그 가운데 가운데 방향이 꼬리 자리 tail에서 각거리가 가장 먼 구역이다.</summary>
        public static int NextRegionOf(IReadOnlyList<float> shares, IReadOnlyList<Vector3> centers, Vector3 tail, float regionShare, float tangleTie)
        {
            if (shares == null || centers == null) return -1;
            int n = Mathf.Min(shares.Count, centers.Count);
            float lowest = float.PositiveInfinity;
            for (int r = 0; r < n; r++)
            {
                if (!IsCombed(shares[r], regionShare)) lowest = Mathf.Min(lowest, shares[r]);
            }
            if (float.IsPositiveInfinity(lowest)) return -1;
            float limit = lowest + Mathf.Max(0f, tangleTie) + 1e-6f;
            int next = -1;
            float farthest = -1f;
            for (int r = 0; r < n; r++)
            {
                if (IsCombed(shares[r], regionShare) || shares[r] > limit) continue;
                float angle = Vector3.Angle(centers[r], tail);
                if (angle <= farthest) continue;
                farthest = angle;
                next = r;
            }
            return next;
        }

        void Update() => Tick(Time.deltaTime, Time.unscaledDeltaTime);

        /// <summary>보이는 꼬리 길이를 deltaSeconds만큼 달성도 쪽으로 옮기고, 끝에 닿으면 TailPopped를 한 번 울린다. Update가 부르고, 편집기 없이 확인할 때는 직접 부른다.</summary>
        public void Tick(float deltaSeconds) => Tick(deltaSeconds, deltaSeconds);

        /// <summary>Tick과 같고, 퍼즐을 닫기까지 기다린 시간은 waitSeconds로 센다(Update는 timeScale에 묶이지 않는 시간을 준다).</summary>
        public void Tick(float deltaSeconds, float waitSeconds)
        {
            TailShown = BallCatLogic.TailFollow(TailShown, Achievement, deltaSeconds);
            if (!tailPopped && TailShown >= 1f)
            {
                tailPopped = true;
                RaiseTailPopped();
            }

            // 퍼즐 닫기: 정리가 끝난 뒤 TailPopped가 울린 다음에, 안 울려도 FinishWaitSeconds 뒤에는 꼭 부른다.
            // 꼬리 메시(BallCatParts)가 없는 씬에서도 이 Tick이 돌므로 같은 길로 닫힌다.
            // 꼬리 당기기가 있는 씬(HoldFinish)에서는 꼬리가 뽑힐 때까지 기다리고, 뽑힌 뒤(FinishAfterPull) 정한 시간 뒤에 닫는다.
            if (finishPending && !HoldFinish)
            {
                finishWaited += Mathf.Max(0f, waitSeconds);
                if (pulledOut ? finishWaited >= pulledOutWait : tailPopped || finishWaited >= FinishWaitSeconds)
                {
                    finishPending = false;
                    if (PuzzleFlow.IsRunning) PuzzleFlow.Finish(true);
                }
            }
        }

        public void Init(SphereField field, ZeroFinder finder, HairRenderer hair, HairyBallSettings settings)
        {
            if (this.finder != null) this.finder.Found -= OnFound;
            this.field = field;
            this.finder = finder;
            this.hair = hair;
            this.settings = settings;
            Progress = 0f;
            RawAchievement = 0f;
            IsCleared = false;
            FarthestDegrees = -1f;
            regionCenters = null;
            NextRegion = -1;
            // 처음 장의 값을 한 번 재어 달성도 0%로 삼는다.
            startRaw = field != null && field.IsReady ? Measure() : 0f;
            TailShown = 0f;
            tailPopped = false;
            finishPending = false;
            finishWaited = 0f;
            pulledOut = false;
            FinishAsked = false;
            PlaceMarker();
            if (hair != null) hair.SetProgress(0f);
            if (finder != null) finder.Found += OnFound;
        }

        void OnDestroy()
        {
            if (finder != null) finder.Found -= OnFound;
        }

        /// <summary>털을 모을 곳(꼬리 자리)의 방향(장의 로컬 단위 벡터). 동그라미, 꼬리, 끝 판정, 화살표, 붓이 모두 이 한 함수를 거친다.
        /// 얼굴이 붙는 공(settings가 없거나 tailOppositeFace가 켜진 값)은 얼굴 가운데의 정반대(BallFaceLogic.TailDirection)이고,
        /// 얼굴 겹이 없는 고양이 씬(HairSurface가 tailOppositeFace를 끈 복사본)만 tailDirection 칸을 읽는다.</summary>
        public static Vector3 TailOf(HairyBallSettings settings)
        {
            if (settings == null || settings.tailOppositeFace) return BallFaceLogic.TailDirection;
            if (settings.tailDirection.sqrMagnitude < 1e-8f) return Vector3.back;
            return settings.tailDirection.normalized;
        }

        /// <summary>지수가 0이 아닌 영점 가운데 꼬리에서 가장 먼 것의 각거리(도). 그런 영점이 없으면 -1.</summary>
        public static float Farthest(IReadOnlyList<Zero> zeros, Vector3 tail)
        {
            float farthest = -1f;
            if (zeros == null) return farthest;
            for (int i = 0; i < zeros.Count; i++)
            {
                if (zeros[i].index == 0) continue; // 털이 서지 않는 짧은 벡터 자리는 세지 않는다
                farthest = Mathf.Max(farthest, Vector3.Angle(zeros[i].position, tail));
            }
            return farthest;
        }

        // 장이 바뀐 프레임에만 온다(영점 찾기가 다시 센 뒤). 달성도는 여기서만 다시 센다.
        void OnFound()
        {
            if (finder != null && settings != null) FarthestDegrees = Farthest(finder.Zeros, TailOf(settings));
            Recount();
        }

        float NeedShare() => settings != null ? settings.gatherRegionShare : DefaultRegionShare;

        // 지금 장에서 구역마다의 비율과 다음에 빗을 구역을 다시 세고, 눈금을 펴기 전 달성도(RegionAchievement)를 돌려준다.
        float Measure()
        {
            Vector3 tail = TailOf(settings);
            int count = Mathf.Max(1, settings != null ? settings.gatherRegionCount : DefaultRegionCount);
            float pole = settings != null ? settings.gatherPoleDegrees : DefaultPoleDegrees;
            IReadOnlyList<Vector3> points = field.Vertices;
            if (regionCenters == null || regionCenters.Length != count || regionOf == null || regionOf.Length != points.Count
                || regionsTail != tail || !Mathf.Approximately(regionsPole, pole))
            {
                regionCenters = BuildRegionCenters(count);
                regionOf = AssignRegions(points, regionCenters, tail, pole);
                regionShares = new float[count];
                regionCounts = new int[count];
                regionsTail = tail;
                regionsPole = pole;
            }
            float angle = settings != null ? settings.gatherAngleDegrees : DefaultAngleDegrees;
            float minLength = (settings != null ? settings.gatherMinLength : DefaultMinLength) * field.MeanLength();
            float need = NeedShare();
            CountRegionShares(points, field.Vectors, regionOf, tail, angle, minLength, regionShares, regionCounts);
            float tie = settings != null ? settings.gatherTangleTie : DefaultTangleTie;
            NextRegion = NextRegionOf(regionShares, regionCenters, tail, need, tie);
            nextMark = InRange(NextRegion)
                ? MarkSpotOf(points, field.Vectors, regionOf, NextRegion, regionCenters[NextRegion], tail, angle, minLength)
                : Vector3.zero;
            return RegionAchievement(regionShares, need);
        }

        /// <summary>지금 장에서 달성도를 다시 센다. 장의 정점(아이코스피어, 고르게 놓인 점)이 표본이다. 보이는 진행률이 1에 닿으면(날것이 clearAtAchievement 이상) 정리를 끝낸다.
        /// 정리가 끝난 뒤에는 세지 않는다(털이 흐트러져도 되돌리지 않는다). 장이 바뀐 뒤 OnFound가 부르고, 편집기 없이 확인할 때는 직접 부른다.</summary>
        public void Recount()
        {
            if (field == null || !field.IsReady || IsCleared) return;
            float raw = Measure();
            RawAchievement = FromStart(raw, startRaw);
            // 보이는 진행률은 여기 한 곳에서 가중치를 씌운다: 화면 글, 정리 끝, 꼬리 길이, 배경 일그러짐과 색 변환이 모두 이 값을 따라간다.
            float progress = ShownAchievement(VisibleAchievement(RawAchievement, settings != null ? settings.clearAtAchievement : DefaultClearAt),
                settings != null ? settings.progressWeightPower : DefaultWeightPower);
            if (!Mathf.Approximately(progress, Progress))
            {
                Progress = progress;
                if (hair != null) hair.SetProgress(progress);
                ProgressChanged?.Invoke(progress);
            }
            RegionsChanged?.Invoke();

            // 정리 끝은 화면에 보일 숫자(ShownPercent)가 100이 되는 때다. 기준을 못 넘은 구역이 남아 있어도 끝난다.
            if (IsClearAt(progress)) Clear();
        }

        void Clear()
        {
            if (IsCleared) return;
            IsCleared = true;
            Progress = 1f;
            NextRegion = -1;
            if (hair != null) hair.SetProgress(1f);
            Cleared?.Invoke();
            // 바로 닫지 않는다: 꼬리가 다 자라 TailPopped가 울린 뒤(늦어도 FinishWaitSeconds 뒤) Tick이 PuzzleFlow.Finish(true)를 부른다.
            if (PuzzleFlow.IsRunning)
            {
                finishPending = true;
                finishWaited = 0f;
            }
        }

        // 꼬리 자리와 방향을 월드로 바꿔 TailPopped를 울린다. 듣는 쪽에서 예외가 나도 다음 프레임은 이어진다.
        void RaiseTailPopped()
        {
            if (TailPopped == null) return;
            Vector3 tail = TailOf(settings);
            Transform ball = field != null ? field.transform : transform;
            try
            {
                TailPopped.Invoke(ball.TransformPoint(tail), ball.TransformDirection(tail).normalized);
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
            }
        }

        void PlaceMarker()
        {
            if (field == null) return;
            if (marker == null)
            {
                marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                marker.name = "Tail Goal Marker";
                var markerCollider = marker.GetComponent<Collider>();
                if (markerCollider != null) DestroyImmediate(markerCollider); // 붓 광선을 막지 않게 바로 지운다
                marker.transform.SetParent(field.transform, false);
                var markerRenderer = marker.GetComponent<Renderer>();
                if (finder != null && finder.MarkerMaterial != null) markerRenderer.sharedMaterial = finder.MarkerMaterial;
                var block = new MaterialPropertyBlock();
                markerRenderer.GetPropertyBlock(block);
                block.SetColor("_BaseColor", markerColor);
                block.SetColor("_Color", markerColor);
                markerRenderer.SetPropertyBlock(block);
            }
            marker.transform.localPosition = TailOf(settings) * markerLift;
            marker.transform.localScale = Vector3.one * markerSize;
        }
    }
}
