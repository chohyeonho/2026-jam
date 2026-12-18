// 털난 공의 꼬리 목표. 털이 꼬리 자리로 모인 정도(달성도 0~1)를 재고, 달성도가 1에 닿으면 정리가 끝난다.
// 장이 바뀔 때마다(영점 찾기가 다시 센 뒤) 공 위 표본 점마다 털 방향이 꼬리 자리로 가는 겉면 위 방향과 맞는 몫을 평균해(GatheredShare) 달성도를 내고, 정리 끝은 한 번만 처리한다.
// 화면 글, 꼬리 길이, 끝 판정이 모두 이 달성도 하나를 읽는다. 털이 솟는 지점과 꼬리의 각거리(FarthestDegrees)는 확인용으로만 남긴다.
// 퍼즐로 열렸으면(PuzzleFlow.IsRunning) 꼬리가 다 자란 뒤(TailPopped 뒤, 늦어도 정리 끝에서 1.5초 뒤) PuzzleFlow.Finish(true)를 부르고, 샌드박스로 혼자 열었으면 화면 글만 바뀐다.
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
        float zeroShare = DefaultZeroShare;

        /// <summary>설정이 없을 때 쓰는 문턱: 맞는 몫이 이 값이면 달성도 0, FullShare면 1.</summary>
        public const float DefaultZeroShare = 0.4f;
        public const float DefaultFullShare = 0.75f;

        /// <summary>진척 0~1. 털이 꼬리 자리로 모인 정도다(달성도와 같은 값). 털을 꼬리 쪽으로 빗으면 오르고 흩으면 내린다.</summary>
        public float Progress { get; private set; }
        /// <summary>달성도가 1에 닿았는지. 한 번 true가 되면 그대로 둔다.</summary>
        public bool IsCleared { get; private set; }
        /// <summary>표본 점에서 털 방향이 꼬리 자리 쪽과 맞는 몫의 평균 0~1(문턱을 대기 전 값). 확인용이다.</summary>
        public float Gathered { get; private set; }
        /// <summary>지금 꼬리에서 가장 먼, 털이 솟는 지점까지의 각거리(도). 없으면 -1. 확인용이고 판정에는 쓰지 않는다.</summary>
        public float FarthestDegrees { get; private set; } = -1f;
        /// <summary>꼬리 방향(장의 로컬 단위 구 위).</summary>
        public Vector3 TailDirection => TailOf(settings);
        /// <summary>이 판의 값 에셋. Init 전에는 null. 꼬리 흔들림 값(BallCatParts)이 여기서 읽는다.</summary>
        public HairyBallSettings Settings => settings;

        /// <summary>판정이 쓰는 꼬리 목표 반경(도). 지수가 0이 아닌 영점이 모두 꼬리에서 이 각도 안이면 정리 끝이다. 값 에셋이 없으면 0.</summary>
        public float GoalRadiusDegrees => settings != null ? settings.goalRadiusDegrees : 0f;

        /// <summary>진척이 바뀔 때. 0~1.</summary>
        public event Action<float> ProgressChanged;
        /// <summary>정리가 끝났을 때 한 번.</summary>
        public event Action Cleared;
        /// <summary>달성도 0~1(0 아무것도 안 됨, 1 다 됨). 털이 꼬리 자리로 모인 정도다. 화면 글(ZeroHud), 꼬리 길이, 끝 판정이 이 값 하나를 읽는다.</summary>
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

        /// <summary>달성도 셈. 진척을 0~1로 자른 값이고, 정리가 끝났으면 1이다.</summary>
        public static float AchievementOf(float progress, bool cleared) => cleared ? 1f : Mathf.Clamp01(progress);

        /// <summary>털이 꼬리 자리로 모인 몫 0~1. 표본 점 points(단위 구 위)마다 그 점의 털 방향 vectors[i]와, 그 점에서 꼬리 자리 tail로 가는 겉면 위 방향의 내적(0 아래는 0)을 평균한다.
        /// 털 길이는 보지 않고 방향만 본다. 털이 없는(길이 0) 점은 0으로 세고, 꼬리 자리와 그 정반대 점(가는 방향이 없다)은 세지 않는다.
        /// 모두 꼬리 쪽이면 1, 모두 반대쪽이면 0, 아무렇게나 흩어져 있으면 1/π(약 0.32)쯤이다.</summary>
        public static float GatheredShare(IReadOnlyList<Vector3> points, IReadOnlyList<Vector3> vectors, Vector3 tail)
        {
            if (points == null || vectors == null || tail.sqrMagnitude < 1e-12f) return 0f;
            Vector3 t = tail.normalized;
            int n = Mathf.Min(points.Count, vectors.Count);
            float sum = 0f;
            int counted = 0;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = points[i];
                if (p.sqrMagnitude < 1e-12f) continue;
                p.Normalize();
                Vector3 toTail = t - p * Vector3.Dot(t, p);
                float toTailLength = toTail.magnitude;
                if (toTailLength < 1e-3f) continue;
                counted++;
                Vector3 v = vectors[i];
                v -= p * Vector3.Dot(v, p);
                float length = v.magnitude;
                if (length < 1e-6f) continue;
                float dot = Vector3.Dot(v, toTail) / (length * toTailLength);
                if (dot > 0f) sum += dot;
            }
            return counted > 0 ? Mathf.Clamp01(sum / counted) : 0f;
        }

        /// <summary>모인 몫 share를 달성도 0~1로 바꾼다. zeroShare에서 0, fullShare에서 1이고 그 사이는 곧게 잇는다.</summary>
        public static float AchievementFor(float share, float zeroShare, float fullShare)
        {
            if (fullShare - zeroShare <= 1e-4f) return share >= fullShare ? 1f : 0f;
            return Mathf.Clamp01((share - zeroShare) / (fullShare - zeroShare));
        }

        /// <summary>달성도 0의 문턱. 설정값 settingZero와 처음 장의 모인 몫 startShare 가운데 작은 쪽이다. 처음 장이 0%에서 시작해, 빗자마자 오르게 한다.</summary>
        public static float ZeroShareFor(float settingZero, float startShare) => Mathf.Min(settingZero, startShare);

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
            if (finishPending)
            {
                finishWaited += Mathf.Max(0f, waitSeconds);
                if (tailPopped || finishWaited >= FinishWaitSeconds)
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
            IsCleared = false;
            FarthestDegrees = -1f;
            // 처음 장의 모인 몫을 한 번 재어 달성도 0의 문턱을 정한다.
            Gathered = field != null && field.IsReady ? GatheredShare(field.Vertices, field.Vectors, TailOf(settings)) : 0f;
            zeroShare = ZeroShareFor(settings != null ? settings.gatherZeroShare : DefaultZeroShare, Gathered);
            TailShown = 0f;
            tailPopped = false;
            finishPending = false;
            finishWaited = 0f;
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

        /// <summary>지금 장에서 달성도를 다시 센다. 장의 정점(아이코스피어, 고르게 놓인 점)이 표본이다. 달성도가 1에 닿으면 정리를 끝낸다. 장이 바뀐 뒤 OnFound가 부르고, 편집기 없이 확인할 때는 직접 부른다.</summary>
        public void Recount()
        {
            if (field == null || !field.IsReady || IsCleared) return;
            Gathered = GatheredShare(field.Vertices, field.Vectors, TailOf(settings));
            float full = settings != null ? settings.gatherFullShare : DefaultFullShare;
            float progress = AchievementFor(Gathered, zeroShare, full);
            if (!Mathf.Approximately(progress, Progress))
            {
                Progress = progress;
                if (hair != null) hair.SetProgress(progress);
                ProgressChanged?.Invoke(progress);
            }

            if (progress >= 1f) Clear();
        }

        void Clear()
        {
            if (IsCleared) return;
            IsCleared = true;
            Progress = 1f;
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
