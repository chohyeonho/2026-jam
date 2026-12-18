// 구의 털을 리본 하나씩(정점 4, 삼각형 2) 한 메시로 그린다. 뿌리는 피보나치 구로 고르게 두고,
// 뿌리에서 읽은 벡터 쪽으로 눕힌다. 벡터가 짧아져도 털 길이는 기본 길이 아래로 줄이지 않고, 짧을수록 털 끝을 법선 쪽으로 일으켜
// 털이 뾰족하게 솟는 지점(털난 공 정리의 0, 영점)에서 털이 곧게 선다. 그 지점 바로 위에는 바깥쪽 축으로 곧게 솟는 뾰족한 털 하나를
// 따로 세우고(두 장을 엇갈려 어느 쪽에서도 보인다), 둘레 털은 더 굵고 높게 세우며 털끝을 그 지점 위 한 꼭짓점 쪽으로 모아
// 뾰족한 원뿔 다발로 보이게 한다. 선 털의 리본 너비는 털과 법선에 함께 수직으로 두어, 정면(위)에서 봐도 털 면이 보인다.
// 장이나 영점이 바뀐 프레임에 한 번 정점을 고친다.
// 꼬리 목표의 진척(SetProgress)이 오르면 털 길이가 고르게 되고 꼬리 둘레 털이 부풀어 일어선다. 진척이 바뀐 때만 다시 셈한다.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BeforeJam.HairyBall
{
    public class HairRenderer : MonoBehaviour
    {
        // 털이 뾰족하게 솟는 지점마다 곧게 솟는 털 한 가닥을 리본 두 장(엇갈림)으로 그린다. 그 털을 그릴 지점 수의 위다.
        const int MaxSpikes = 8;
        const int QuadsPerSpike = 2;
        // 곧게 솟는 털 끝의 너비 몫. 뿌리 너비에 곱해 끝을 뾰족하게 한다.
        const float SpikeTipTaper = 0.2f;
        // 털과 법선 사이 각의 사인이 이보다 크면 리본 너비를 털과 법선에 함께 수직으로 둔다(그 아래는 눕는 쪽 접선 기준과 섞는다).
        const float FaceBlendSin = 0.2f;

        [Tooltip("정점 색을 쓰는 재질(URP Unlit 정점 색). 다음 단계에서 만든다.")]
        [SerializeField] Material hairMaterial;
        [SerializeField] Color rootColor = new Color(0.22f, 0.13f, 0.07f, 1f);
        [SerializeField] Color tipColor = new Color(0.96f, 0.82f, 0.56f, 1f);
        [Tooltip("뿌리를 구 표면에서 띄우는 높이(구 반지름 1 기준). 몸통 구와 겹쳐 깜박이지 않게 한다.")]
        [SerializeField] float rootLift = 0.002f;
        [SerializeField] float maxLengthScale = 1.5f;
        [SerializeField] float tipLiftRatio = 0.25f;

        SphereField field;
        ZeroFinder finder;
        HairyBallSettings settings;
        GameObject hairObject;
        Mesh mesh;
        Vector3[] roots;
        int[] rootTriangles;
        Vector3[] rootBary;
        Vector3[] positions;
        bool dirty;
        float progress;

        public Mesh Mesh => mesh;
        /// <summary>꼬리 목표의 진척 0~1. 꼬리 둘레 털이 부풀고 나머지 털 길이가 고르게 되는 정도다.</summary>
        public float Progress => progress;

        /// <summary>진척을 바꾼다. 값이 바뀐 때만 다음 LateUpdate에 털을 한 번 고친다.</summary>
        public void SetProgress(float value)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(value, progress)) return;
            progress = value;
            dirty = true;
        }

        public void Init(SphereField field, HairyBallSettings settings)
        {
            if (this.field != null) this.field.Changed -= OnChanged;
            if (finder != null) finder.Found -= OnChanged;
            this.field = field;
            this.settings = settings;
            // 털이 뾰족하게 솟는 지점 둘레 털을 세우려고 같은 공의 영점 찾기를 읽는다. 없으면 둘레 털은 세우지 않는다.
            finder = GetComponent<ZeroFinder>();
            BuildRoots();
            BuildMesh();
            field.Changed += OnChanged;
            if (finder != null) finder.Found += OnChanged;
            UpdateHair();
        }

        void OnDestroy()
        {
            if (field != null) field.Changed -= OnChanged;
            if (finder != null) finder.Found -= OnChanged;
            if (mesh != null) Destroy(mesh);
        }

        void OnChanged() => dirty = true;

        void LateUpdate()
        {
            if (!dirty) return;
            dirty = false;
            UpdateHair();
        }

        void BuildRoots()
        {
            int count = Mathf.Max(1, settings.hairCount);
            roots = new Vector3[count];
            rootTriangles = new int[count];
            rootBary = new Vector3[count];
            float goldenAngle = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < count; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / count;
                float ring = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                float phi = i * goldenAngle;
                roots[i] = new Vector3(Mathf.Cos(phi) * ring, y, Mathf.Sin(phi) * ring).normalized;
                field.FindTriangle(roots[i], out int tri, out Vector3 bary);
                rootTriangles[i] = Mathf.Max(0, tri);
                rootBary[i] = bary;
            }
        }

        void BuildMesh()
        {
            if (hairObject == null)
            {
                // 털 정점은 장의 로컬 단위 구 좌표라 장의 transform 아래에 둔다.
                hairObject = new GameObject("Hair", typeof(MeshFilter), typeof(MeshRenderer));
                hairObject.transform.SetParent(field.transform, false);
            }
            if (mesh != null) Destroy(mesh);
            mesh = new Mesh { name = "Hair", indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();

            // 뿌리 털 다음에 털이 뾰족하게 솟는 지점마다 곧게 솟는 털의 리본을 둔다.
            int count = roots.Length + MaxSpikes * QuadsPerSpike;
            positions = new Vector3[count * 4];
            var colors = new Color[count * 4];
            var indices = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                int v = i * 4;
                colors[v] = rootColor;
                colors[v + 1] = rootColor;
                colors[v + 2] = tipColor;
                colors[v + 3] = tipColor;
                // 차례 0,2,1 / 0,3,2는 바깥(법선 쪽)에서 앞면이다.
                int k = i * 6;
                indices[k] = v; indices[k + 1] = v + 2; indices[k + 2] = v + 1;
                indices[k + 3] = v; indices[k + 4] = v + 3; indices[k + 5] = v + 2;
            }
            mesh.SetVertices(positions);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0, false);
            float reach = 1f + rootLift + settings.hairLength * maxLengthScale * Mathf.Max(1f, settings.tailBulge)
                * Mathf.Max(1f, settings.swirlHeightScale) * Mathf.Max(1f, settings.spikeLengthScale) * 1.5f;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (2f * reach));

            hairObject.GetComponent<MeshFilter>().sharedMesh = mesh;
            var meshRenderer = hairObject.GetComponent<MeshRenderer>();
            if (hairMaterial != null) meshRenderer.sharedMaterial = hairMaterial;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
        }

        public void UpdateHair()
        {
            if (field == null || !field.IsReady || mesh == null) return;
            float mean = field.MeanLength();
            if (mean < 1e-6f) mean = 1f;
            float halfWidth = settings.hairWidth * 0.5f;
            Vector3 tail = HairyBallGoal.TailOf(settings);
            float tailRadius = Mathf.Max(1f, settings.tailRadiusDegrees);
            float bulge = Mathf.Max(1f, settings.tailBulge);
            float standUp = Mathf.Max(0f, settings.standUpLength);
            float swirlRadius = Mathf.Max(0f, settings.swirlRadiusDegrees);
            float gatherRadius = Mathf.Max(swirlRadius, settings.spikeGatherDegrees);
            float swirlWidth = Mathf.Max(1f, settings.swirlWidthScale);
            float swirlHeight = Mathf.Max(1f, settings.swirlHeightScale);
            float spikeConverge = Mathf.Clamp01(settings.spikeConverge);
            IReadOnlyList<Zero> zeros = finder != null ? finder.Zeros : null;
            for (int i = 0; i < roots.Length; i++)
            {
                Vector3 n = roots[i];
                // 꼬리 둘레 몫 w: 꼬리 한가운데 1, 꼬리 둘레 반경 끝에서 0으로 부드럽게 준다.
                float w = progress > 0f ? 1f - Mathf.SmoothStep(0f, 1f, Vector3.Angle(n, tail) / tailRadius) : 0f;
                Vector3 v = field.EvaluateAt(rootTriangles[i], rootBary[i], n);
                float magnitude = v.magnitude;
                Vector3 root = n * (1f + rootLift);
                // 눕는 쪽 접선. 영점 위면 기존의 대체 접선을 쓴다.
                Vector3 tangent = magnitude > 1e-6f
                    ? v / magnitude
                    : Vector3.Cross(n, Mathf.Abs(n.x) < 0.9f ? Vector3.right : Vector3.up).normalized;
                float relative = magnitude / mean;
                // 벡터가 짧아도 털 길이는 기본 길이 아래로 줄이지 않는다. 대신 짧을수록 털 끝을 법선 쪽으로 일으킨다.
                float length = settings.hairLength * Mathf.Clamp(relative, 1f, Mathf.Max(1f, maxLengthScale));
                float lie = standUp > 1e-6f ? SmoothStep01(relative / standUp) : 1f;
                Vector3 dir = Vector3.Lerp(n, tangent, lie);
                if (progress > 0f)
                {
                    // 털 길이를 기본 길이 쪽으로 고르게(매끈하게) 한 뒤, 꼬리 둘레는 부풀기 배율 쪽으로 늘린다.
                    length = Mathf.Lerp(length, settings.hairLength, progress);
                    length *= 1f + (bulge - 1f) * progress * w;
                }
                float width = halfWidth;
                // 털이 뾰족하게 솟는 지점 둘레(swirl) 털은 더 굵고 높게 세운다. 더 넓은 둘레(gather) 털은 털끝을 그 지점 위
                // 꼭짓점 쪽으로 기울여 털끝들이 한 점으로 모이는 원뿔 다발이 되게 하고, 선 털이 정면에서 점으로만 보여
                // 생기던 어두운 빈자리를 기운 털 면으로 메운다.
                float swirl = SwirlWeight(n, zeros, swirlRadius, out Vector3 spikeAxis);
                float gather = SwirlWeight(n, zeros, gatherRadius, out Vector3 gatherAxis);
                if (swirl > 0f)
                {
                    dir = Vector3.Lerp(dir, n, swirl);
                    length *= Mathf.Lerp(1f, swirlHeight, swirl);
                }
                if (gather > 0f)
                {
                    width *= Mathf.Lerp(1f, swirlWidth, Mathf.Max(swirl, gather));
                    // 꼭짓점: 그 지점의 바깥쪽 축(공 중심에서 영점으로 가는 방향) 위, 가운데 털 끝 높이.
                    Vector3 apex = gatherAxis * (1f + rootLift + settings.hairLength * swirlHeight);
                    Vector3 toApex = apex - root;
                    if (toApex.sqrMagnitude > 1e-12f)
                        dir = Vector3.Lerp(dir.normalized, toApex.normalized, gather * spikeConverge);
                }
                dir = dir.sqrMagnitude > 1e-12f ? dir.normalized : n;
                // 리본 너비 방향. 눕는 털은 전처럼 Cross(n, 접선)이고, 법선에서 기운 털은 Cross(털, n)으로 두어
                // 리본 면이 바깥(법선 쪽)을 되도록 향하게 한다. 그래야 꼭짓점 쪽으로 기운 털이 정면에서 옆면(두께 0)으로 보이지 않는다.
                Vector3 flatSide = Vector3.Cross(n, tangent).normalized;
                Vector3 faceSide = Vector3.Cross(dir, n);
                float lean = faceSide.magnitude;
                Vector3 sideDir = flatSide;
                if (lean > 1e-6f)
                {
                    faceSide /= lean;
                    if (Vector3.Dot(faceSide, flatSide) < 0f) faceSide = -faceSide;
                    sideDir = Vector3.Lerp(flatSide, faceSide, SmoothStep01(lean / FaceBlendSin)).normalized;
                }
                Vector3 side = sideDir * width;
                // 꼬리 둘레 털은 진척만큼 더 일어선다.
                Vector3 tip = root + dir * length + n * (length * (tipLiftRatio + 0.5f * progress * w));
                int k = i * 4;
                positions[k] = root - side;
                positions[k + 1] = root + side;
                positions[k + 2] = tip + side;
                positions[k + 3] = tip - side;
            }
            UpdateSpikes(zeros, halfWidth * swirlWidth, settings.hairLength * swirlHeight * Mathf.Max(1f, settings.spikeLengthScale));
            mesh.SetVertices(positions);
        }

        /// <summary>털이 뾰족하게 솟는 지점마다 바로 위에 바깥쪽 축으로 곧게 솟는 털 하나를, 엇갈린 리본 두 장으로 그린다.
        /// 끝은 좁혀 뾰족하게 하고, 둘레 털 끝(꼭짓점)보다 높이 솟게 한다. 쓰지 않는 칸은 한 점으로 접어 보이지 않게 한다.</summary>
        void UpdateSpikes(IReadOnlyList<Zero> zeros, float spikeHalfWidth, float spikeLength)
        {
            int baseQuad = roots.Length;
            int used = 0;
            if (zeros != null && spikeLength > 0f)
            {
                for (int j = 0; j < zeros.Count && used < MaxSpikes; j++)
                {
                    if (zeros[j].index == 0 || zeros[j].position.sqrMagnitude < 1e-12f) continue;
                    Vector3 axis = zeros[j].position.normalized;
                    Vector3 root = axis * (1f + rootLift);
                    Vector3 tip = root + axis * (spikeLength * (1f + tipLiftRatio));
                    Vector3 a = Vector3.Cross(axis, Mathf.Abs(axis.x) < 0.9f ? Vector3.right : Vector3.up).normalized;
                    Vector3 b = Vector3.Cross(axis, a).normalized;
                    for (int q = 0; q < QuadsPerSpike; q++)
                    {
                        Vector3 side = (q == 0 ? a : b) * spikeHalfWidth;
                        int k = (baseQuad + used * QuadsPerSpike + q) * 4;
                        positions[k] = root - side;
                        positions[k + 1] = root + side;
                        positions[k + 2] = tip + side * SpikeTipTaper;
                        positions[k + 3] = tip - side * SpikeTipTaper;
                    }
                    used++;
                }
            }
            for (int s = used * QuadsPerSpike; s < MaxSpikes * QuadsPerSpike; s++)
            {
                int k = (baseQuad + s) * 4;
                positions[k] = positions[k + 1] = positions[k + 2] = positions[k + 3] = Vector3.zero;
            }
        }

        /// <summary>뿌리 n이 털이 뾰족하게 솟는 지점(지수가 0이 아닌 영점) 둘레 radiusDegrees 안에 있으면 가운데 1, 반경 끝 0인 몫. 아니면 0.
        /// axis는 몫이 가장 큰 그 지점의 바깥쪽 축(단위 벡터), 없으면 n이다.</summary>
        static float SwirlWeight(Vector3 n, IReadOnlyList<Zero> zeros, float radiusDegrees, out Vector3 axis)
        {
            axis = n;
            if (zeros == null || radiusDegrees <= 1e-4f) return 0f;
            float best = 0f;
            for (int j = 0; j < zeros.Count; j++)
            {
                if (zeros[j].index == 0) continue;
                float angle = Vector3.Angle(n, zeros[j].position);
                if (angle >= radiusDegrees) continue;
                float weight = 1f - SmoothStep01(angle / radiusDegrees);
                if (weight <= best) continue;
                best = weight;
                axis = zeros[j].position.sqrMagnitude > 1e-12f ? zeros[j].position.normalized : n;
            }
            return best;
        }

        // Mathf.SmoothStep은 보간 함수라 GLSL smoothstep(0, 1, t)과 다르다. 그래서 따로 둔다.
        static float SmoothStep01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
