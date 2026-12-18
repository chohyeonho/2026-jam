// 왼쪽 단추를 누른 채 끌면 구의 털을 빗는다. 닿은 점 사이를 붓 반지름 절반 간격으로 이어
// 붓 둘레 정점 벡터를 빗질 쪽으로 부드럽게 섞는다. 길이는 정규화하지 않아 반대로 빗으면 0에 가까워진다.
// 빗질을 털이 뾰족하게 솟는 지점(털난 공 정리의 0, 영점)에서 grabRadius 안에서 시작하면 그 지점을 잡고, 그 둘레 장을 빗질 쪽으로
// 옮겨 실어 영점이 따라오게 한다. 꼬리 목표 반경 안의 털은 goalHoldFactor만큼 덜 움직여, 들어온 지점이 쉽게 빠져나가지 않는다.
using System.Collections.Generic;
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
        ZeroFinder finder;
        bool grabbing;
        bool zerosFresh;
        Vector3 grabbed;
        readonly List<int> movedIndex = new List<int>();
        readonly List<Vector3> movedVector = new List<Vector3>();

        /// <summary>지금 털이 뾰족하게 솟는 지점을 잡고 끄는 중인지.</summary>
        public bool IsGrabbing => grabbing;
        /// <summary>잡은 지점의 자리(장의 로컬 단위 구 위). 잡지 않았으면 마지막 자리다.</summary>
        public Vector3 GrabbedZero => grabbed;

        public void Init(SphereField field, HairyBallSettings settings, SphereCollider sphereCollider, Camera viewCamera)
        {
            this.field = field;
            this.settings = settings;
            if (sphereCollider != null) this.sphereCollider = sphereCollider;
            if (viewCamera != null) this.viewCamera = viewCamera;
            if (finder != null) finder.Found -= OnFound;
            finder = GetComponent<ZeroFinder>();
            if (finder != null) finder.Found += OnFound;
            dragging = false;
            grabbing = false;
        }

        void OnDestroy()
        {
            if (finder != null) finder.Found -= OnFound;
        }

        void OnFound() => zerosFresh = true;

        void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || field == null || settings == null || !field.IsReady) return;
            if (!mouse.leftButton.isPressed || !TryHit(mouse.position.ReadValue(), out Vector3 local))
            {
                if (dragging) EndStroke();
                dragging = false;
                return;
            }
            if (!dragging)
            {
                dragging = true;
                lastLocal = local;
                BeginStroke(local);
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

        /// <summary>빗질을 at(로컬 단위 구 위)에서 시작한다. at에서 grabRadius(도) 안에 털이 뾰족하게 솟는 지점이 있으면 가장 가까운 것을 잡는다. 잡았으면 true.</summary>
        public bool BeginStroke(Vector3 at)
        {
            grabbing = false;
            zerosFresh = false;
            if (settings == null || settings.grabRadius <= 0f || at.sqrMagnitude < 1e-12f) return false;
            if (TryNearestZero(at.normalized, settings.grabRadius, out Vector3 zero))
            {
                grabbing = true;
                grabbed = zero;
            }
            return grabbing;
        }

        /// <summary>빗질을 끝낸다. 잡은 지점을 놓는다.</summary>
        public void EndStroke() => grabbing = false;

        /// <summary>로컬 단위 구 위 두 점 사이 한 번의 빗질. 붓 중심은 to다. 털이 뾰족하게 솟는 지점을 잡았으면 빗는 대신 그 지점을 끈다.</summary>
        public void Stroke(Vector3 from, Vector3 to)
        {
            if (field == null || settings == null || !field.IsReady) return;
            Vector3 d = to - from;
            if (d.sqrMagnitude < 1e-12f) return;
            if (grabbing)
            {
                Drag(d);
                field.NotifyChanged();
                return;
            }
            Vector3 center = to.normalized;
            float radius = Mathf.Max(settings.brushRadius, 1e-4f);
            float mean = field.MeanLength();
            if (mean < 1e-4f) mean = 1f;

            var vertices = field.Vertices;
            var vectors = field.Vectors;
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector3 n = vertices[i];
                float distance = Mathf.Acos(Mathf.Clamp(Vector3.Dot(n, center), -1f, 1f));
                if (distance >= radius) continue;
                Vector3 projected = Vector3.ProjectOnPlane(d, n);
                if (projected.sqrMagnitude < 1e-12f) continue;
                float weight = settings.brushStrength * (1f - SmoothStep01(distance / radius)) * Hold(n);
                field.SetVector(i, Vector3.Lerp(vectors[i], projected.normalized * mean, weight));
            }
            field.NotifyChanged();
        }

        // 잡은 털이 뾰족하게 솟는 지점을 빗질 d 쪽으로 끈다. 그 지점이 따라갈 몫(grabStrength, 꼬리 목표 안이면 goalHoldFactor만큼 덜)만큼
        // 자리를 정하고, 그 자리 둘레를 구면 위에서 휘어 옮긴다(휨 옮김). 가운데(붓 반지름의 grabCoreFraction 안)는 통째로 돌려 옮기고,
        // 바깥 고리는 옮기는 몫이 0까지 부드럽게 줄어든다. 옛 벡터와 옮긴 벡터를 섞지 않으니, 영점은 옮긴 자리에 그대로 선다.
        // (예전에는 옛 벡터와 옮긴 벡터를 가중치 0.7 이하로 섞어, 남은 옛 장이 영점을 제자리로 되돌려 꼬리에서 67도쯤에서 멈췄다.)
        void Drag(Vector3 d)
        {
            // 영점 찾기는 프레임 끝에 다시 세니, 새로 센 뒤에 한 번만 잡은 자리를 찾은 영점에 맞춘다.
            if (zerosFresh)
            {
                zerosFresh = false;
                if (TryNearestZero(grabbed, settings.grabRadius, out Vector3 found)) grabbed = found;
            }
            Vector3 move = Vector3.ProjectOnPlane(d, grabbed);
            if (move.sqrMagnitude < 1e-12f) return;
            float follow = Mathf.Clamp01(settings.grabStrength) * Hold(grabbed);
            if (follow <= 0f) return;
            Vector3 full = (grabbed + move).normalized;
            Vector3 target = Vector3.Slerp(grabbed, full, follow).normalized;
            float total = Vector3.Angle(grabbed, target) * Mathf.Deg2Rad;
            if (total < 1e-6f) return;

            float radius = Mathf.Max(settings.brushRadius, 1e-4f);
            float core = radius * Mathf.Clamp(settings.grabCoreFraction, 0f, 0.95f);
            float ring = Mathf.Max(radius - core, 1e-4f);
            // 고리에서 옮기는 몫이 너무 가파르면 털이 접혀 겹친다. 한 번에 고리 너비의 0.4보다 많이 옮기지 않게 나눈다.
            int pieces = Mathf.Max(1, Mathf.CeilToInt(total / (ring * 0.4f)));
            Vector3 from = grabbed;
            for (int p = 1; p <= pieces; p++)
            {
                Vector3 to = Vector3.Slerp(grabbed, target, p / (float)pieces).normalized;
                Warp(from, to, radius, core, ring);
                from = to;
            }
            grabbed = target;
        }

        // from 자리를 to 자리로 옮기는 휨 옮김 한 번. to 둘레 radius 안의 정점마다, 그 자리로 옮겨 올 옛 자리를 거꾸로 찾아 그 벡터를 돌려 싣는다.
        void Warp(Vector3 from, Vector3 to, float radius, float core, float ring)
        {
            Quaternion rotation = Quaternion.FromToRotation(from, to);
            var vertices = field.Vertices;
            movedIndex.Clear();
            movedVector.Clear();
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector3 n = vertices[i];
                float distance = Mathf.Acos(Mathf.Clamp(Vector3.Dot(n, to), -1f, 1f));
                if (distance >= radius) continue;
                float share = distance <= core ? 1f : 1f - SmoothStep01((distance - core) / ring);
                if (share <= 0f) continue;
                Quaternion part = Quaternion.Slerp(Quaternion.identity, rotation, share);
                Vector3 source = (Quaternion.Inverse(part) * n).normalized;
                field.FindTriangle(source, out int tri, out Vector3 bary);
                movedIndex.Add(i);
                movedVector.Add(Vector3.ProjectOnPlane(part * field.EvaluateAt(Mathf.Max(0, tri), bary, source), n));
            }
            // 모두 옛 장에서 읽은 뒤에 쓴다.
            for (int j = 0; j < movedIndex.Count; j++) field.SetVector(movedIndex[j], movedVector[j]);
        }

        // 꼬리 목표 반경 안이면 1 - goalHoldFactor, 밖이면 1.
        float Hold(Vector3 n)
        {
            if (Vector3.Angle(n, HairyBallGoal.TailOf(settings)) > settings.goalRadiusDegrees) return 1f;
            return 1f - Mathf.Clamp01(settings.goalHoldFactor);
        }

        bool TryNearestZero(Vector3 at, float radiusDegrees, out Vector3 zero)
        {
            zero = Vector3.zero;
            if (finder == null) return false;
            var zeros = finder.Zeros;
            float best = radiusDegrees;
            bool found = false;
            for (int i = 0; i < zeros.Count; i++)
            {
                if (zeros[i].index == 0) continue;
                float angle = Vector3.Angle(at, zeros[i].position);
                if (angle > best) continue;
                best = angle;
                zero = zeros[i].position.normalized;
                found = true;
            }
            return found;
        }

        // Mathf.SmoothStep은 보간 함수라 GLSL smoothstep(0, 1, t)과 다르다. 그래서 따로 둔다.
        static float SmoothStep01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
