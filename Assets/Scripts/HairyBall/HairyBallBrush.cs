// 왼쪽 단추를 누른 채 끌면 구의 털을 빗는다. 닿은 점 사이를 붓 반지름 절반 간격으로 이어
// 붓 둘레 정점 벡터를 빗질 쪽으로 부드럽게 섞는다. 길이는 정규화하지 않아 반대로 빗으면 0에 가까워진다.
// 털이 뾰족하게 솟는 지점(털난 공 정리의 0, 영점)은 손으로 잡아 옮기지 않는다. 빗어서 장이 바뀐 결과로만 생기고 옮겨 간다.
// 꼬리 목표 반경 안에서는 goalHoldFactor만큼 덜 빗겨, 들어온 지점이 쉽게 빠져나가지 않는다.
using UnityEngine;
using UnityEngine.InputSystem;

namespace BeforeJam.HairyBall
{
    public class HairyBallBrush : MonoBehaviour
    {
        [SerializeField] SphereField field;
        [SerializeField] HairyBallSettings settings;
        [SerializeField] SphereCollider sphereCollider;
        [SerializeField] Camera viewCamera;
        [SerializeField] float maxRayDistance = 100f;

        bool dragging;
        Vector3 lastLocal;

        /// <summary>지금 왼쪽 끌기로 공을 빗는 중인지(포인터가 공 위에 있다).</summary>
        public bool IsCombing => dragging;
        /// <summary>빗이 지금 닿은 자리(장의 로컬 단위 구 위). 빗는 중이 아니면 마지막 자리다.</summary>
        public Vector3 CombPoint => lastLocal;
        /// <summary>Stroke가 털(장)을 실제로 바꾼 횟수. 빗질 효과(CombSpark)가 이 값이 는 프레임에만 털이 밀렸다고 본다.</summary>
        public int FieldChanges { get; private set; }
        public HairyBallSettings Settings => settings;
        /// <summary>켜면 왼쪽 끌기가 털을 빗지 않는다. 꼬리를 잡아 당기는 동안(TailPullLayer) 켠다. Stroke를 직접 부르는 것은 막지 않는다.</summary>
        public bool InputBlocked { get; set; }
        /// <summary>켜면 왼쪽 끌기가 털을 빗지 않는다. 미니게임 조작 안내(MinigameHelp)가 떠 있는 동안과 닫은 그 프레임, 닫은 클릭을 놓을 때까지 켠다. InputBlocked와 따로라 꼬리 당기기가 이 값을 덮지 않는다.</summary>
        public bool HelpBlocked { get; set; }

        public void Init(SphereField field, HairyBallSettings settings, SphereCollider sphereCollider, Camera viewCamera)
        {
            this.field = field;
            this.settings = settings;
            if (sphereCollider != null) this.sphereCollider = sphereCollider;
            if (viewCamera != null) this.viewCamera = viewCamera;
            dragging = false;
        }

        void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || field == null || settings == null || !field.IsReady) return;
            if (InputBlocked || HelpBlocked || MinigameHelp.BlocksMouse || !mouse.leftButton.isPressed || !TryHit(mouse.position.ReadValue(), out Vector3 local))
            {
                dragging = false;
                return;
            }
            if (!dragging)
            {
                dragging = true;
                lastLocal = local;
                return;
            }

            float angle = Vector3.Angle(lastLocal, local) * Mathf.Deg2Rad;
            if (angle < 1e-5f) return;
            float step = Mathf.Max(settings.brushRadius * 0.5f, 1e-3f);
            int steps = Mathf.Max(1, Mathf.CeilToInt(angle / step));
            Vector3 previous = lastLocal;
            for (int i = 1; i <= steps; i++)
            {
                Vector3 current = Vector3.Slerp(lastLocal, local, i / (float)steps).normalized;
                Stroke(previous, current);
                previous = current;
            }
            lastLocal = local;
        }

        bool TryHit(Vector2 screenPoint, out Vector3 local)
        {
            local = Vector3.zero;
            Camera cam = viewCamera != null ? viewCamera : Camera.main;
            if (cam == null) return false;
            Ray ray = cam.ScreenPointToRay(screenPoint);
            if (!Physics.Raycast(ray, out RaycastHit hit, maxRayDistance)) return false;
            if (sphereCollider != null && hit.collider != sphereCollider) return false;
            Vector3 p = field.transform.InverseTransformPoint(hit.point);
            if (p.sqrMagnitude < 1e-12f) return false;
            local = p.normalized;
            return true;
        }

        /// <summary>로컬 단위 구 위 두 점 사이 한 번의 빗질. 붓 중심은 to다.</summary>
        public void Stroke(Vector3 from, Vector3 to)
        {
            if (field == null || settings == null || !field.IsReady) return;
            Vector3 d = to - from;
            if (d.sqrMagnitude < 1e-12f) return;
            Vector3 center = to.normalized;
            float radius = Mathf.Max(settings.brushRadius, 1e-4f);
            float mean = field.MeanLength();
            if (mean < 1e-4f) mean = 1f;

            var vertices = field.Vertices;
            var vectors = field.Vectors;
            bool any = false;
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector3 n = vertices[i];
                float distance = Mathf.Acos(Mathf.Clamp(Vector3.Dot(n, center), -1f, 1f));
                Vector3 v = vectors[i];
                bool changed = false;
                if (distance < radius)
                {
                    Vector3 projected = Vector3.ProjectOnPlane(d, n);
                    if (projected.sqrMagnitude >= 1e-12f)
                    {
                        float weight = settings.brushStrength * (1f - SmoothStep01(distance / radius)) * Hold(n);
                        v = Vector3.Lerp(v, projected.normalized * mean, weight);
                        changed = true;
                    }
                }
                // 빗이 민 털이 앞쪽과 양옆 둘레로 밀려 그곳 털을 흐트러뜨린다(CombSpillLogic). 뒤쪽은 그대로다.
                float spill = CombSpillLogic.Weight(center, d, n, radius, settings.combSpillReach, settings.combSpillStrength,
                    settings.combSpillSideRatio, settings.combSpill, out Vector3 push);
                if (spill > 0f)
                {
                    v = CombSpillLogic.Disturb(v, push, spill * Hold(n), mean);
                    changed = true;
                }
                if (changed)
                {
                    field.SetVector(i, v);
                    any = true;
                }
            }
            if (any) FieldChanges++;
            field.NotifyChanged();
        }

        // 꼬리 목표 반경 안이면 1 - goalHoldFactor, 밖이면 1.
        float Hold(Vector3 n)
        {
            if (Vector3.Angle(n, HairyBallGoal.TailOf(settings)) > settings.goalRadiusDegrees) return 1f;
            return 1f - Mathf.Clamp01(settings.goalHoldFactor);
        }

        // Mathf.SmoothStep은 보간 함수라 GLSL smoothstep(0, 1, t)과 다르다. 그래서 따로 둔다.
        static float SmoothStep01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
